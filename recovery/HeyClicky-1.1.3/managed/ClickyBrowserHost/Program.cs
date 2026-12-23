namespace HeyClicky.BrowserHost;

internal static class Program
{
    private static async Task<int> Main()
    {
        try
        {
            using var bridge = new McpBridgeTransport(McpBridgeTransport.DefaultConnectionFilePath());
            await BrowserHostSession.RunAsync(Console.OpenStandardInput(), Console.OpenStandardOutput(), bridge).ConfigureAwait(false);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"ClickyBrowserHost stopped: {ex.GetType().Name}");
            return 1;
        }
    }
}
