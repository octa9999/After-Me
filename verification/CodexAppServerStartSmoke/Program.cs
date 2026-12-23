using System.Reflection;
using System.Text.Json.Nodes;
using HeyClicky.Agents;
using HeyClicky.Agents.Runtime;

var executable = CodexCliPaths.ResolveExecutable();
var home = CodexCliPaths.ResolveHome();
if (!File.Exists(executable)) throw new FileNotFoundException("Installed Codex CLI was not found.", executable);

var processType = typeof(AgentService).Assembly.GetType("HeyClicky.Agents.Runtime.CodexAppServerProcess", throwOnError: true)!;
var start = processType.GetMethod("Start", BindingFlags.Public | BindingFlags.Static)
    ?? throw new MissingMethodException(processType.FullName, "Start");
var managedEnvironment = new Dictionary<string, string>(StringComparer.Ordinal)
{
    ["CLICKY_USE_CODEX_ACCOUNT"] = "1",
};
var overrides = new Dictionary<string, string>(StringComparer.Ordinal)
{
    ["model_provider"] = "\"openai\"",
    ["approval_policy"] = "\"never\"",
    ["sandbox_mode"] = "\"read-only\"",
};

IDisposable? process = null;
try
{
    process = (IDisposable?)start.Invoke(null, new object?[] { executable, home, managedEnvironment, overrides })
        ?? throw new InvalidOperationException("CodexAppServerProcess.Start returned no process.");
    var client = processType.GetProperty("Client")?.GetValue(process)
        ?? throw new InvalidOperationException("Codex app-server client was not created.");
    var clientType = client.GetType();
    var sendRequest = clientType.GetMethod("SendRequestAsync", new[]
    {
        typeof(string), typeof(JsonObject), typeof(TimeSpan?), typeof(CancellationToken),
    }) ?? throw new MissingMethodException(clientType.FullName, "SendRequestAsync");
    var sendNotification = clientType.GetMethod("SendNotificationAsync", new[] { typeof(string), typeof(JsonObject) })
        ?? throw new MissingMethodException(clientType.FullName, "SendNotificationAsync");

    async Task<JsonObject> Request(string method, JsonObject? parameters = null)
    {
        var task = (Task<JsonObject>?)sendRequest.Invoke(client, new object?[] { method, parameters, TimeSpan.FromSeconds(30), CancellationToken.None })
            ?? throw new InvalidOperationException($"Codex RPC {method} returned no task.");
        return await task;
    }

    var initialized = await Request("initialize", new JsonObject
    {
        ["clientInfo"] = new JsonObject { ["name"] = "OpenClickyProcessStartSmoke", ["title"] = "Open Clicky", ["version"] = "1.0.0" },
        ["capabilities"] = new JsonObject { ["experimentalApi"] = true },
    });
    if (initialized.Count == 0) throw new InvalidOperationException("Codex initialize returned no session data.");
    await (Task<bool>?)sendNotification.Invoke(client, new object?[] { "initialized", null })!;

    var account = await Request("account/read", new JsonObject { ["includePlanTypes"] = true });
    var limits = await Request("account/rateLimits/read", new JsonObject());
    var login = await Request("account/login/start", new JsonObject { ["type"] = "chatgpt" });
    var loginUrl = login["authUrl"]?.GetValue<string>() ?? login["url"]?.GetValue<string>();
    if (!Uri.TryCreate(loginUrl, UriKind.Absolute, out var authUri) || authUri.Scheme != Uri.UriSchemeHttps)
        throw new InvalidOperationException("Codex ChatGPT login did not return an HTTPS authorization URL.");

    var modelsResult = await Request("model/list", new JsonObject { ["includeHidden"] = false });
    var models = modelsResult["data"] as JsonArray ?? modelsResult["models"] as JsonArray;
    var model = models?.OfType<JsonObject>().Select(item => item["id"]?.GetValue<string>() ?? item["slug"]?.GetValue<string>() ?? item["model"]?.GetValue<string>()).FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
    if (string.IsNullOrWhiteSpace(model)) throw new InvalidOperationException("Codex did not return an available model.");

    var turnDone = new TaskCompletionSource<JsonObject>(TaskCreationOptions.RunContinuationsAsynchronously);
    var output = new System.Text.StringBuilder();
    var notificationEvent = clientType.GetEvent("Notification") ?? throw new MissingMemberException(clientType.FullName, "Notification");
    Action<string, JsonObject?> onNotification = (method, parameters) =>
    {
        if (method == "item/agentMessage/delta") output.Append(parameters?["delta"]?.GetValue<string>());
        if (method == "turn/completed") turnDone.TrySetResult(parameters ?? new JsonObject());
        if (method == "turn/failed") turnDone.TrySetException(new InvalidOperationException("Codex smoke turn failed."));
    };
    notificationEvent.AddEventHandler(client, onNotification);
    var thread = await Request("thread/start", new JsonObject
    {
        ["model"] = model,
        ["cwd"] = Path.GetTempPath(),
        ["approvalPolicy"] = "never",
        ["sandbox"] = "read-only",
        ["ephemeral"] = true,
    });
    var threadId = thread["thread"]?["id"]?.GetValue<string>() ?? throw new InvalidOperationException("No ephemeral Codex thread id.");
    await Request("turn/start", new JsonObject
    {
        ["threadId"] = threadId,
        ["model"] = model,
        ["effort"] = "low",
        ["approvalPolicy"] = "never",
        ["sandboxPolicy"] = new JsonObject { ["type"] = "readOnly", ["networkAccess"] = false },
        ["input"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = "Reply with exactly OPEN_CLICKY_PROCESS_START_OK. Do not use tools." }),
    });
    var completed = await turnDone.Task.WaitAsync(TimeSpan.FromSeconds(90));
    if (completed["turn"]?["status"]?.GetValue<string>() == "failed" || !output.ToString().Contains("OPEN_CLICKY_PROCESS_START_OK", StringComparison.Ordinal))
        throw new InvalidOperationException("Codex app-server turn did not return the expected text.");

    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new
    {
        passed = true,
        processStartInfoPath = "CodexAppServerProcess.Start",
        serverInitialized = true,
        initializeFields = initialized.Select(item => item.Key).ToArray(),
        chatgptLoginUrlReturned = true,
        loginHost = authUri.Host,
        accountReadFields = account.Select(item => item.Key).ToArray(),
        usageReadFields = limits.Select(item => item.Key).ToArray(),
        modelListed = true,
        turnResponseVerified = true,
        response = "OPEN_CLICKY_PROCESS_START_OK",
    }));
}
finally
{
    process?.Dispose();
}
