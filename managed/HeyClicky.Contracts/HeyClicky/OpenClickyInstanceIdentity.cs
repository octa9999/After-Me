namespace HeyClicky;

/// <summary>
/// Keeps the Open Clicky single-instance channel separate from the legacy HeyClicky app.
/// </summary>
public static class OpenClickyInstanceIdentity
{
	public const string Default = "OpenClicky";

	public static string Resolve(string? overrideId) =>
		string.IsNullOrWhiteSpace(overrideId) ? Default : overrideId;
}
