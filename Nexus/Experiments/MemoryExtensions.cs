using System.Text;

public static class MemoryExtensions
{
    public static string AsString(this IEnumerable<ReadOnlyMemory<byte>> chunks, Encoding? encoding = null)
    {
        encoding ??= Encoding.UTF8;

        // Compute total length to allocate buffer once
        var totalLength = chunks.Sum(c => c.Length);
        var buffer = new byte[totalLength];
        var offset = 0;

        foreach (var chunk in chunks)
        {
            chunk.Span.CopyTo(buffer.AsSpan(offset));
            offset += chunk.Length;
        }

        return encoding.GetString(buffer);
    }
}