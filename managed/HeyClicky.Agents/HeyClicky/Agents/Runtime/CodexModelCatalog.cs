using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;

namespace HeyClicky.Agents.Runtime;

public sealed class CodexModelCatalog
{
	private string[] models = Array.Empty<string>();

	public IReadOnlyList<string> Models => Volatile.Read(ref models);

	public static string? SelectModel(IReadOnlyList<string> available, string? saved, string requested)
	{
		bool IsAvailable(string? model) => !string.IsNullOrWhiteSpace(model)
			&& available.Contains(model, StringComparer.Ordinal);

		if (IsAvailable(saved)) return saved;
		if (IsAvailable(requested)) return requested;
		if (string.Equals(requested, "gpt-6-luna", StringComparison.Ordinal)
			&& IsAvailable("gpt-5.6-luna")) return "gpt-5.6-luna";
		return available.FirstOrDefault();
	}

	public void Update(JsonObject response)
	{
		IEnumerable<JsonNode?> entries = response["models"] is JsonArray list
			? list
			: response["data"] is JsonArray data ? data : Array.Empty<JsonNode?>();
		string[] choices = entries.OfType<JsonObject>()
			.Select(item => item["slug"]?.GetValue<string>() ?? item["id"]?.GetValue<string>() ?? item["model"]?.GetValue<string>())
			.Where(name => !string.IsNullOrWhiteSpace(name))
			.Cast<string>()
			.Distinct(StringComparer.Ordinal)
			.ToArray();

		if (choices.Length > 0)
			Volatile.Write(ref models, choices);
	}
}
