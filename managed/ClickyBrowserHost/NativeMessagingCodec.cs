using System.Buffers.Binary;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HeyClicky.BrowserHost;

public static class NativeMessagingCodec
{
    public const int MaximumMessageBytes = 64 * 1024 * 1024;

    public static async Task<JsonObject?> ReadAsync(Stream input, CancellationToken cancellationToken = default)
    {
        var header = new byte[sizeof(uint)];
        var first = await input.ReadAsync(header.AsMemory(0, 1), cancellationToken).ConfigureAwait(false);
        if (first == 0) return null;
        await ReadExactlyAsync(input, header.AsMemory(1), cancellationToken).ConfigureAwait(false);

        var length = BinaryPrimitives.ReadUInt32LittleEndian(header);
        if (length == 0 || length > MaximumMessageBytes)
            throw new InvalidDataException($"Native message length {length} is outside the supported range.");

        var payload = new byte[(int)length];
        await ReadExactlyAsync(input, payload, cancellationToken).ConfigureAwait(false);
        try
        {
            return JsonNode.Parse(payload) as JsonObject
                ?? throw new InvalidDataException("Native message must contain a JSON object.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Native message contains invalid JSON.", ex);
        }
    }

    public static async Task WriteAsync(Stream output, JsonObject message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        var payload = JsonSerializer.SerializeToUtf8Bytes(message);
        if (payload.Length == 0 || payload.Length > MaximumMessageBytes)
            throw new InvalidDataException($"Native message length {payload.Length} is outside the supported range.");

        var header = new byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32LittleEndian(header, (uint)payload.Length);
        await output.WriteAsync(header, cancellationToken).ConfigureAwait(false);
        await output.WriteAsync(payload, cancellationToken).ConfigureAwait(false);
        await output.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task ReadExactlyAsync(Stream input, Memory<byte> buffer, CancellationToken cancellationToken)
    {
        while (!buffer.IsEmpty)
        {
            var read = await input.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
            if (read == 0) throw new EndOfStreamException("Native message ended before the declared frame length.");
            buffer = buffer[read..];
        }
    }
}
