using System.Buffers;
using System.Text.Json;

namespace Experiments;

public partial class Document4Builder
{
    public async Task ReadJsonUtf8StreamAsync(Stream utf8source)
    {
        byte[] byteBuffer = new byte[100];

        JsonReaderState jsonReaderState = new(new JsonReaderOptions() { });

        int leftoverLength = 0;
        int bytesRead;

        while ((bytesRead = await utf8source.ReadAsync(byteBuffer.AsMemory(leftoverLength, byteBuffer.Length - leftoverLength))) > 0)
        {
            bool isFinalBlock = bytesRead < byteBuffer.Length - leftoverLength;
            int blockSize = bytesRead + leftoverLength;
            Span<byte> readerBuffer = byteBuffer[0..blockSize];
            Utf8JsonReader reader = new(readerBuffer, isFinalBlock, jsonReaderState);

            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.Comment)
                {
                    continue;
                }
                if (reader.HasValueSequence)
                {
                    ReadToken(reader.ValueSequence.ToArray(), (TokenType)reader.TokenType);
                }
                else
                {
                    ReadToken(reader.ValueSpan.ToArray(), (TokenType)reader.TokenType);
                }
            }

            jsonReaderState = reader.CurrentState;
            //pathReaderState = pathReader.CurrentState;
            int bytesConsumed = (int)reader.BytesConsumed;
            leftoverLength = 0;

            //this is true if buffer cuts off in-progress json token
            if (bytesConsumed < blockSize)
            {
                //create a span over the leftover portion
                ReadOnlySpan<byte> leftover = byteBuffer.AsSpan(start: bytesConsumed);

                //resize our buffer for next time if we were unable to parse any tokens (meaning a single token is too big too fit)
                if (bytesConsumed == 0)
                    Array.Resize(ref byteBuffer, byteBuffer.Length * 2);

                //copy our left over to the start of the buffer for next time
                leftover.CopyTo(byteBuffer);
                //note our leftover length, which controls where our buffer starts to get filled
                leftoverLength = leftover.Length;
            }
        }
    }
}