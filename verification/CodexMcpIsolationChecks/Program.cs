using HeyClicky.Agents.Runtime;

const string userConfig = """
    [mcp_servers.node_repl]
    command = "node"

    [mcp_servers."browser.tools".env]
    TOKEN = "not-copied-or-logged"

    [mcp_servers.'legacy-server']
    url = "https://example.invalid/mcp"
    """;

string[] names = CodexMcpConfigIsolation.ParseDeclaredServerNames(userConfig).ToArray();
string[] expected = ["node_repl", "browser.tools", "legacy-server"];
if (!names.SequenceEqual(expected, StringComparer.Ordinal))
    throw new InvalidOperationException($"MCP table parser returned [{string.Join(", ", names)}].");

IReadOnlyDictionary<string, string> overrides = CodexMcpConfigIsolation.DisableServerOverrides(names);
if (overrides.Count != expected.Length
    || overrides.GetValueOrDefault("mcp_servers.node_repl.enabled") != "false"
    || overrides.GetValueOrDefault("mcp_servers.\"browser.tools\".enabled") != "false"
    || overrides.GetValueOrDefault("mcp_servers.legacy-server.enabled") != "false")
    throw new InvalidOperationException("MCP config overrides did not disable every discovered server using safe TOML key syntax.");

string temporaryHome = Path.Combine(Path.GetTempPath(), "open-clicky-codex-mcp-isolation-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(temporaryHome);
try
{
    string configPath = Path.Combine(temporaryHome, "config.toml");
    File.WriteAllText(configPath, userConfig);
    string before = File.ReadAllText(configPath);
    string[] fromDisk = CodexMcpConfigIsolation.ReadDeclaredServerNames(temporaryHome).ToArray();
    _ = CodexMcpConfigIsolation.DisableServerOverrides(fromDisk);
    if (File.ReadAllText(configPath) != before)
        throw new InvalidOperationException("Generating per-process MCP overrides must never modify the user's Codex config.");
    if (CodexMcpConfigIsolation.ReadDeclaredServerNames(Path.Combine(temporaryHome, "missing" )).Count != 0)
        throw new InvalidOperationException("A missing Codex config must produce an empty MCP list.");
}
finally
{
    Directory.Delete(temporaryHome, recursive: true);
}

Console.WriteLine("Codex global MCP isolation parsing, override, and read-only config checks passed.");
