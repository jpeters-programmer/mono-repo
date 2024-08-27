using System.Buffers;
using System.Text;
using System.Text.Json;
using System.Text.Unicode;

namespace Nexus.Core;


public class Tokenizer
{
    
    public static ITokenCreator TokenCreator { get; set; } = null!;

    public static async ValueTask WriteToDocument(Stream utf8source, NsonSettings settings = default)
    {
        byte[] byteBuffer = new byte[100];

        JsonReaderState jsonReaderState = new(new JsonReaderOptions() { });

        int leftoverLength = 0;
        int bytesRead;
        int depth = 0;

        byte[] pathBuffer = new byte[settings.MaxPathSize];
        PathReader.State pathReaderState = new();
        PathKey lastPathKeyCreated = 0;
        ValueKey lastValueKeyCreated = 0;

        int[] pathSet = new int[settings.MaxPathSetSize];


        while ((bytesRead = await utf8source.ReadAsync(byteBuffer.AsMemory(leftoverLength, byteBuffer.Length - leftoverLength))) > 0)
        {
            bool isFinalBlock = bytesRead < byteBuffer.Length - leftoverLength;
            int blockSize = bytesRead + leftoverLength;
            Span<byte> readerBuffer = byteBuffer[0..blockSize];
            Utf8JsonReader reader = new(readerBuffer, isFinalBlock, jsonReaderState);

            int dataBufferIndex = 0;

            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.StartObject)
                {
                    depth++;
                }
                else if (reader.TokenType == JsonTokenType.EndObject)
                {
                    depth--;
                }
                else if (reader.TokenType == JsonTokenType.StartArray)
                {
                }
                else if (reader.TokenType == JsonTokenType.EndArray)
                {
                }
                else if (reader.TokenType == JsonTokenType.PropertyName)
                {
                    if (reader.HasValueSequence)
                    {
                    }
                    else
                    {
                    }

                    //lastPathKeyCreated = GetOrCreatePathToken(ref pathReader);
                }
                else if (reader.TokenType == JsonTokenType.Number)
                {
                    PackedNumber packedNumber = reader.HasValueSequence switch
                    {
                        true => new(reader.ValueSequence.ToArray()),
                        false => new(reader.ValueSpan)
                    };

                    if (settings.ShouldEmbed(packedNumber))
                    {

                    }

                    lastValueKeyCreated = GetOrCreateValueToken(reader);

                }
                else if (reader.TokenType == JsonTokenType.String)
                {
                    lastValueKeyCreated = GetOrCreateValueToken(reader);
                }

                dataBufferIndex++;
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

        //the order of token creation is important
        //we want to create the path token prior to creating the pathset token       
        if (lastPathKeyCreated.Key > TokenCreator.PathToken)
            await TokenCreator.WaitForPathTokenPersist(lastPathKeyCreated);

        //we want to potentially block on this call while our token values are potentially still be created in the background
        if (!Cache.TryGetPathSetKey(pathSet, out var pathSetKey))
            pathSetKey = await TokenCreator.CreatePathSetToken(pathSet);

        //we wait for values last as they are the most likely to take the longest
        if (lastValueKeyCreated.Key > TokenCreator.ValueToken)
            await TokenCreator.WaitForValueTokenPersist(lastValueKeyCreated);

        //write the pathsetkey

        static ValueKey GetOrCreateValueToken(Utf8JsonReader reader)
        {
            TokenMemory tokenMemory = ConvertToMemory(reader);
            if (!Cache.TryGetValueKey(tokenMemory, out var valueKey))
            {
                valueKey = TokenCreator.CreateValueToken(tokenMemory);
                Cache.AddValueKey(tokenMemory, valueKey);
            }
            return valueKey;
        }
    }

    public static PathKey GetOrCreatePathToken(ref PathReader pathReader)
    {
        return GetOrCreatePathToken(pathReader.Path.ToArray());
    }
    public static PathKey GetOrCreatePathToken(byte[] path)
    {
        TokenMemory tokenMemory = new(path);
        if (!Cache.TryGetPathKey(tokenMemory, out var pathKey))
        {
            pathKey = TokenCreator.CreatePathToken(tokenMemory);
            Cache.AddPathKey(tokenMemory, pathKey);
        }

        return pathKey;
    }

    public static ReadOnlyMemory<byte> ConvertToMemory(Utf8JsonReader utf8JsonReader)
    {
        if (utf8JsonReader.HasValueSequence)
        {
            var bytes = new byte[utf8JsonReader.ValueSequence.Length];
            utf8JsonReader.ValueSequence.CopyTo(bytes);
            return new ReadOnlyMemory<byte>(bytes);
        }
        else
        {
            var bytes = new byte[utf8JsonReader.ValueSpan.Length];
            utf8JsonReader.ValueSpan.CopyTo(bytes);
            return new ReadOnlyMemory<byte>(bytes);
        }
    }


}

public interface ITokenCreator
{
    int PathToken { get; }
    int ValueToken { get; }

    ValueTask<PathSetKey> CreatePathSetToken(int[] pathSet);
    PathKey CreatePathToken(TokenMemory tokenMemory);
    ValueKey CreateValueToken(TokenMemory tokenMemory);
    ValueTask WaitForPathTokenPersist(PathKey lastPathKeyCreated);
    ValueTask WaitForValueTokenPersist(ValueKey lastValueKeyCreated);
}

public record struct ValueKey(int Key)
{
    public static implicit operator ValueKey(int value)
    {
        return new ValueKey(value);
    }
}

public record struct PathKey(int Key)
{
    public static implicit operator PathKey(int value)
    {
        return new PathKey(value);
    }
}
public record struct PathSetKey(int Key)
{
    public static implicit operator PathSetKey(int value)
    {
        return new PathSetKey(value);
    }
}


public ref struct PathReader
{
    private readonly Span<byte> buffer;
    public State CurrentState;
    private const byte DOT = (byte)'.';

    public PathReader(byte[] buffer) : this()
    {
        this.buffer = buffer;
        CurrentState = default;
    }

    public PathReader(byte[] buffer, State state) : this()
    {
        this.buffer = buffer;
        this.CurrentState = state;
    }

    public void Update(in ReadOnlySpan<byte> input, int forDepth)
    {
        CalcualteWritePosition(forDepth);
        input.CopyTo(buffer[CurrentState.pos..]);
        UpdateState(input.Length, forDepth);
    }


    public void Update(in ReadOnlySequence<byte> input, int forDepth)
    {
        CalcualteWritePosition(forDepth);
        input.CopyTo(buffer[CurrentState.pos..]);
        UpdateState((int)input.Length, forDepth);
    }

    private void UpdateState(int length, int forDepth)
    {
        CurrentState.pos += length;

        buffer[CurrentState.pos] = DOT;
        CurrentState.pos++;
        CurrentState.depth = forDepth;
    }
    private void CalcualteWritePosition(int atDepth)
    {
        int depthIncrease = atDepth - CurrentState.depth;
        if (depthIncrease > 1)
            throw new ArgumentOutOfRangeException(nameof(atDepth), "The depth level cannot increase by more than one from the last call to Write");

        if (depthIncrease <= 0)
            CurrentState.pos = FindWritePosition(Math.Abs(depthIncrease));

        //if (depthIncrease == 1)  //don't need to do anything, the pos is already where we need it to be
    }

    public int FindWritePosition(int qty)
    {
        qty++;
        for (int i = CurrentState.pos - 2; i > 0; i--)
        {
            if (buffer[i] == DOT)
                qty--;

            if (qty == 0)
            {
                return i + 1;
            }
        }

        return 0;
    }
    public ReadOnlySpan<byte> Path => buffer[0..CurrentState.pos];

    public record struct State(int pos, int depth);
}

public struct NsonSettings
{
    public int MaxPathSize = 100;
    public int MaxPathSetSize = 1000;
    public int PackedNumberPlaceholder = 0;
    private Func<PackedNumber, bool> shouldEmbed;

    public NsonSettings()
    {
        shouldEmbed = (pn) =>
        {
            var (left, right) = pn.PackedType.GetComponentSizes();
            //1-999
            if (left < 4 && right == 0)
                return false;

            return true;
        };
    }

    public NsonSettings(int maxPathSize, int maxPathSetSize, Func<PackedNumber, bool> shouldEmbed)
    {
        MaxPathSize = maxPathSize;
        MaxPathSetSize = maxPathSetSize;
        this.shouldEmbed = shouldEmbed;
    }

    public bool ShouldEmbed(PackedNumber packedNumber) => shouldEmbed(packedNumber);
}

public class Document
{
    //public ReadOnlyMemory<byte[]> PathSet {get;set;}
    public PathSetKey PathSetKey {get;set;}
    //public Dictionary<ValueKey, TokenMemory> ValueLookup {get;set;}
    public IEnumerable<PathValuePair> PathValuePairs { get; set; }
}

public class PathValuePair
{
    /// <summary>
    /// Refers to an index within an array of paths
    /// </summary>
    public int PathIndex { get; set; }
    /// <summary>
    /// Refers to a key for a lookup of a value
    /// </summary>
    public int ValueKey { get; set; }
}