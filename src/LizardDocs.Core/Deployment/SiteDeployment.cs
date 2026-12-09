namespace LizardDocs;

public static class SiteDeployment
{
    public static Task<CheckResult> DeployAsync(string root, string? output = null, string? configuration = null, string? siteUrl = null,
        bool dryRun = false, Func<string, CheckResult>? outputValidator = null, CancellationToken cancellationToken = default)
        => ExecuteAsync(root, output, configuration, siteUrl, dryRun, outputValidator, Environment.GetEnvironmentVariable,
            (settings, credentials) => new FtpDeploymentTransport(settings, credentials), cancellationToken);

    internal static async Task<CheckResult> ExecuteAsync(string root, string? output, string? configuration, string? siteUrl, bool dryRun,
        Func<string, CheckResult>? outputValidator, Func<string, string?> environment,
        Func<DeploymentConfiguration, DeploymentCredentials, IDeploymentTransport> createTransport, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        root = Data.Resolve(root);
        var site = SiteConfiguration.Load(root);
        var settings = DeploymentConfiguration.Load(root, configuration, environment);
        output = Data.Resolve(output ?? Path.Combine(root, site.Output));
        var privateConfig = Data.Resolve(configuration ?? Path.Combine(root, DeploymentConfiguration.FileName));
        if (Data.Within(output, privateConfig)) throw new InvalidDataException("Deployment configuration overlaps generated output");
        var statePath = PublishedPages.StatePath(root, settings);
        var stateDirectory = Path.GetDirectoryName(statePath)!;
        if (Data.Resolve(statePath) != statePath || Data.Resolve(statePath + ".lock") != statePath + ".lock" ||
            Data.Within(output, stateDirectory) || Data.Within(stateDirectory, output) || Data.Within(site.SourcePath(root), stateDirectory))
            throw new InvalidDataException("Deployment manifest must be private and cannot overlap source or generated output");
        if (!dryRun) Directory.CreateDirectory(stateDirectory);
        using var gate = dryRun ? null : File.Open(statePath + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        var built = SiteBuilder.Build(root, output, siteUrl, outputValidator);
        if (built.Errors.Count > 0) return built;
        var credentials = dryRun ? null : settings.Credentials(environment);
        var history = new PublishedPages(statePath, credentials?.Username);
        var generatedFiles = Directory.EnumerateFiles(output, "*", SearchOption.AllDirectories)
            .Select(path => (Local: path, Relative: Path.GetRelativePath(output, path).Replace('\\', '/')))
            .Where(file => file.Relative != SiteBuilder.Marker)
            .OrderBy(file => file.Relative == "index.html" ? 2 : file.Relative.EndsWith(".html", StringComparison.Ordinal) ? 1 : 0)
            .ThenBy(file => file.Relative, StringComparer.Ordinal).ToArray();
        foreach (var file in generatedFiles)
            if (SitePaths.Internal(file.Relative) || file.Relative.Any(char.IsControl) || !Data.Within(output, Data.Resolve(file.Local)))
                throw new InvalidDataException("Deployment file leaves the public generated site");
        var current = Data.Array(Data.LoadObject(Path.Combine(output, SiteBuilder.Marker)), "pages")
            .Select(page => Data.String(page, "published page"))
            .Where(page => !page.Equals("404.html", StringComparison.OrdinalIgnoreCase)).ToHashSet(StringComparer.Ordinal);
        if (current.Any(path => !PublishedPages.IsPage(path)))
            throw new InvalidDataException("Invalid published page route");
        var occupied = generatedFiles.Select(file => file.Relative).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = history.Pages.Keys.Where(path => !occupied.Contains(path) &&
            !path.Equals("index.html", StringComparison.OrdinalIgnoreCase)).Order(StringComparer.Ordinal).ToArray();
        var desired = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        if (settings.MissingPages == MissingPagePolicy.ArchiveStub)
            foreach (var page in missing)
            {
                settings.PageReplacements.TryGetValue(page, out var replacement);
                if (replacement is not null && !current.Contains(replacement))
                    throw new InvalidDataException("Replacement is not a currently published page: " + replacement);
                desired.Add(page, PublishedPages.ArchiveStub(page, replacement));
            }
        var changes = missing.Where(page => !desired.TryGetValue(page, out var notice) ||
            PublishedPages.Hash(notice) != history.Pages[page]).ToArray();

        if (dryRun)
        {
            var actions = generatedFiles.Select(file => current.Contains(file.Relative)
                ? (history.Pages.ContainsKey(file.Relative) ? "Update: " : "Add: ") + file.Relative
                : "Upload: " + file.Relative);
            var policyLabel = settings.MissingPages == MissingPagePolicy.ArchiveStub ? "Archive stub" : settings.MissingPages.ToString();
            var names = changes.Select(page => policyLabel + ": " + page);
            return new($"Dry run: {generatedFiles.Length} generated files ready for {(settings.UseTls ? "FTPS" : "FTP")} deployment. No connection made; credentials not read.\n" +
                string.Join('\n', actions.Concat(names)) + "\nMissing-page actions require matching remote files.", []);
        }

        var uploaded = 0;
        var archived = 0;
        var deleted = 0;
        var protectedPages = 0;
        var dirty = false;
        try
        {
            using var transport = createTransport(settings, credentials!);
            await transport.Connect(token);
            string Remote(string relative) => settings.RemotePath.TrimEnd('/') + "/" + relative;
            async Task Replace(string local, string destination)
            {
                token.ThrowIfCancellationRequested();
                var directory = destination[..(destination.LastIndexOf('/') + 1)];
                var temporary = directory + ".lizarddocs-upload-" + Guid.NewGuid().ToString("N");
                try
                {
                    await transport.Upload(local, temporary, token);
                    await transport.Replace(temporary, destination, token);
                }
                catch
                {
                    try { using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(5)); await transport.DeleteTemporary(temporary, cleanup.Token); }
                    catch { /* Preserve the original failure; never expose server replies. */ }
                    throw;
                }
            }
            foreach (var file in generatedFiles)
            {
                var isPage = current.Contains(file.Relative);
                string? digest = null;
                if (isPage) { using var data = File.OpenRead(file.Local); digest = PublishedPages.Hash(data); }
                await Replace(file.Local, Remote(file.Relative));
                if (isPage)
                {
                    // Refresh the stored spelling if a route changes case.
                    history.Pages.Remove(file.Relative);
                    history.Pages.Add(file.Relative, digest!);
                    dirty = true;
                }
                else if (history.Pages.Remove(file.Relative)) dirty = true;
                uploaded++;
            }
            if (settings.MissingPages != MissingPagePolicy.Keep)
                foreach (var page in changes)
                {
                    token.ThrowIfCancellationRequested();
                    var destination = Remote(page);
                    var remoteDigest = await transport.FileDigest(destination, token);
                    if (remoteDigest is null)
                    {
                        history.Pages.Remove(page);
                        dirty = true;
                        continue;
                    }
                    if (remoteDigest != history.Pages[page])
                    {
                        // A custom replacement or one from another publisher is not ours to change.
                        protectedPages++;
                        continue;
                    }
                    if (settings.MissingPages == MissingPagePolicy.Delete)
                    {
                        await transport.DeletePublished(destination, token);
                        history.Pages.Remove(page);
                        deleted++;
                    }
                    else
                    {
                        var local = Path.Combine(stateDirectory, Guid.NewGuid().ToString("N") + ".tmp");
                        try
                        {
                            File.WriteAllBytes(local, desired[page]);
                            await Replace(local, destination);
                            history.Pages[page] = PublishedPages.Hash(desired[page]);
                        }
                        finally { File.Delete(local); }
                        archived++;
                    }
                    dirty = true;
                }
            if (dirty) history.Save();
        }
        catch (OperationCanceledException)
        {
            try { if (dirty) history.Save(); } catch { /* Never mask cancellation. */ }
            throw;
        }
        catch (Exception)
        {
            try { if (dirty) history.Save(); } catch { /* Report deployment failure below. */ }
            return new("Deployment failed.", [$"FTP/FTPS deployment failed after {uploaded} of {generatedFiles.Length} uploads. Check connection, destination permissions and local deployment state. Completed changes may already be live."]);
        }
        return new($"Deployed {uploaded} validated files using {(settings.UseTls ? "FTPS" : "FTP")}. Archived {archived}; deleted {deleted}; left {protectedPages} modified remote pages untouched.", []);
    }
}
