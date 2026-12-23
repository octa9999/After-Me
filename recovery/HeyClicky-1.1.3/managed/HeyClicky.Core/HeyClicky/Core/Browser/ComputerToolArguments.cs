using System;
using System.Globalization;
using System.Text.Json.Nodes;

namespace HeyClicky.Core.Browser;

public static class ComputerToolArguments
{
	public static bool TryReadNumber(JsonNode? node, out double value)
	{
		value = 0;
		if (node is not JsonValue)
			return false;

		if (node.GetValueKind() == System.Text.Json.JsonValueKind.String)
		{
			if (node is JsonValue stringValue && stringValue.TryGetValue<string>(out string? text))
				return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);
			return false;
		}

		string raw = node.ToJsonString();
		return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
			&& double.IsFinite(value);
	}
}
