# LizardDocs.Mcp

Local MCP server over stdio, using the official C# SDK. The underlying CLI is not modified. Install/build that CLI separately.

Build and launch:
```sh
dotnet build src/LizardDocs.Mcp
dotnet src/LizardDocs.Mcp/bin/Debug/net8.0/LizardDocs.Mcp.dll /absolute/workspace /absolute/cli.dll
```

Example MCP client configuration (adjust absolute paths):
```json
{
  "mcpServers": {
    "lizarddocs-mcp": {
      "command": "dotnet",
      "args": ["/absolute/LizardDocs.Mcp.dll", "/absolute/workspace", "/absolute/cli.dll"]
    }
  }
}
```

Use an absolute installed CLI executable instead of its DLL when preferred. The CLI must be trusted, with its own runtime installed. stdout is reserved for MCP; child stdout/stderr are captured with exit code and truncation. Calls are serialized and have a two-minute timeout. Cancellation attempts to terminate the child process tree. Only explicit typed commands are exposed; no arbitrary shell command is accepted.

By default, writes, execution and actual deployment are disabled. The server operator can grant the relevant permissions using --allow-write, --allow-run (DirectSharp), and --allow-deploy (LizardDocs; also needs --allow-write and a confirm tool argument). These flags are local process configuration, not agent-controlled parameters. Use client approval prompts for consequential actions. Run only with trusted local workspaces and CLI binaries: path guards are not OS isolation, compiler includes and site configurations may access other paths, and child processes inherit the local environment. Never expose this as a remote or multi-tenant server. Long-running preview hosting and internal MSBuild orchestration remain CLI/SDK responsibilities. IDE LSP remains separate.

Tool output is JSON text with exitCode, stdout and stderr. A nonzero exitCode is a tool command failure. No real publication is performed by the build workflow.
