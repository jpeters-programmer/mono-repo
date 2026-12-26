using System.Buffers;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Nexus.Core;

namespace Experiments;
/*
instead of having a separate place for associated information
if you are packing data of a known byte size, you can just use a pattern
like one byte for flags, 8 bytes for data
*/

public class SubBytePacking(int bitBlockSize)
{
    private readonly List<byte> bytes = [];

    public bool[] GetBits(int index)
    {
        bool[] res = new bool[2];
        int byteIndex = index / (8 / bitBlockSize);
        int bitIndex = index % (8 / bitBlockSize);
        for(int i = 0; i < bitBlockSize; i++)
        {
            bool b = BitUtils.GetBit(bytes[byteIndex], bitIndex + i);
            res[i] = b;
        }
        return res;
    }

    public void SetBits(int index, bool[] bits)
    {
        if (bits.Length != bitBlockSize)
            throw new ArgumentOutOfRangeException("array not right size");

        int byteIndex = index / (8 / bitBlockSize);

        while (byteIndex > bytes.Count)
            bytes.Add(default);

        int bitIndex = index % (8 / bitBlockSize);
        for(int i = 0; i < bitBlockSize; i++)
        {
            BitUtils.SetBit(bytes[byteIndex], bitIndex + i, bits[i]);   
        }
    }
}

public class SubByteWriter(int bitBlockSize) : SubBytePacking(bitBlockSize)
{
    private int index = 0;

    public void AddBits(bool[] bits)
    {
        SetBits(index++, bits);
    }
}

public class Document4Builder2
{
    private readonly List<Structure> structures = new(10);
    private readonly List<int> arrayLengths = [];
    private readonly List<List<uint>> objectProperties = [];
    private readonly List<uint> objectPropertySets = [];
    private readonly List<uint> valueKeys = [];
    private readonly PackedNumbersCollector packedNumbersCollector = new();
    private ReadOnlyMemory<byte> lastProperty;


    // public Document4 Build()
    // {
    //     return new() 
    //     {
    //         PathSets = [.. objectPropertySets],

    //     };
    // }

    public Structure GetStructure(int up = 0) => structures[^(up + 1)];
    public List<uint> GetObjectFields() => objectProperties[^1];
    public int GetArrayLength() => arrayLengths[^1];

    public void StartArray()
    {
        var structure = GetStructure();
        if (structure == Structure.Array)
        {
            arrayLengths[^1]++;
        }
        else if (structure == Structure.Property)
        {
            FinishAddProperty(FollowedBy.Object);
        }

        structures.Add(Structure.Array);
        arrayLengths.Add(0);
    }

    public void EndArray()
    {
        structures.RemoveAt(structures.Count - 1);
    }

    public void StartObject()
    {
        var structure = GetStructure();
        if (structure == Structure.Array)
        {
            arrayLengths[^1]++;
        }
        else if (structure == Structure.Property)
        {
            FinishAddProperty(FollowedBy.Object);
        }

        structures.Add(Structure.Object);
        objectProperties.Add([]);
    }

    public void EndObject()
    {
        structures.RemoveAt(structures.Count - 1);
        //convert fields to fieldset
        var fields = objectProperties[^1];
        uint pathSet = Document4Cache.Instance.GetOrCreatePathset(fields);
        objectPropertySets.Add(pathSet);
        //remove fields
        objectProperties.RemoveAt(objectProperties.Count - 1);
    }

    public void AddProperty(ReadOnlyMemory<byte> bytes)
    {
        lastProperty = bytes;
    }

    public void AddValue(ReadOnlyMemory<byte> value, ValueType valueType)
    {
        var structure = GetStructure();
        if (structure == Structure.Property)
        {
            FinishAddProperty(FollowedBy.Value);
        }
        else if (structure == Structure.Array)
        {
            arrayLengths[^1]++;
        }

        if (valueType == ValueType.Number)
        {
            PackedNumber pn = new(value.Span);
            var (left, right) = pn.PackedType.GetComponentSizes();
            var shouldPack = (left, right) switch
            {
                ( < 4, 0) => true,
                _ => false
            };
            if (shouldPack)
            {
                packedNumbersCollector.Add(pn);
                valueKeys.Add(Document4Cache.PACKED_REF);
            }
            else
            {
                uint valueKey = Document4Cache.Instance.GetOrCreateValueKey(value);
                valueKeys.Add(valueKey);
            }
        }
        else
        {
            uint valueKey = Document4Cache.Instance.GetOrCreateValueKey(value);
            valueKeys.Add(valueKey);
        }
    }

    private void FinishAddProperty(FollowedBy followedBy)
    {
        uint fieldKey = Document4Cache.Instance.GetOrCreateField(lastProperty, followedBy);
        GetObjectFields().Add(fieldKey);
        lastProperty = null;
    }

    public void AddNull() => AddKnownValue(Document4Cache.NULL_REF);

    public void AddTrue() => AddKnownValue(Document4Cache.TRUE_REF);

    public void AddFalse() => AddKnownValue(Document4Cache.FALSE_REF);

    private void AddKnownValue(ushort key)
    {
        if (GetStructure() == Structure.Array)
            arrayLengths[^1]++;

        valueKeys.Add(key);
    }

    public void ReadJson(string json)
    {
        var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json));
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.Comment)
            {
                continue;
            }

            if (reader.TokenType == JsonTokenType.StartObject)
            {
                StartObject();
            }
            else if (reader.TokenType == JsonTokenType.EndObject)
            {
                EndObject();
            }
            else if (reader.TokenType == JsonTokenType.StartArray)
            {
                StartArray();
            }
            else if (reader.TokenType == JsonTokenType.EndArray)
            {
                EndArray();
            }
            else if (reader.TokenType == JsonTokenType.PropertyName)
            {
                AddProperty(GetBytes(reader));
            }
            else if (reader.TokenType == JsonTokenType.String)
            {
                AddValue(GetBytes(reader), ValueType.String);
            }
            else if (reader.TokenType == JsonTokenType.Number)
            {
                AddValue(GetBytes(reader), ValueType.Number);
            }
            else if (reader.TokenType == JsonTokenType.True)
            {
                AddTrue();
            }
            else if (reader.TokenType == JsonTokenType.False)
            {
                AddFalse();
            }
            else if (reader.TokenType == JsonTokenType.Null)
            {
                AddNull();
            }
        }

        byte[] GetBytes(Utf8JsonReader reader)
        {
            if (reader.HasValueSequence)
            {
                return reader.ValueSequence.ToArray();
            }
            else
            {
                return reader.ValueSpan.ToArray();
            }
        }
    }

}

public enum Structure : byte
{
    Object,
    Property,
    Value,
    Array,
}

public enum ValueType : byte
{
    String,
    Number
}

public class CompactValueKeys
{
    public readonly ReadOnlyMemory<uint> Keys;
    public readonly ReadOnlyMemory<ushort> ShortKeys;
    public readonly ReadOnlyMemory<byte> Flags;

    public CompactValueKeys(List<uint> valueKeys)
    {
        Span<uint> span = CollectionsMarshal.AsSpan(valueKeys);
        int count = 0;
        int shortCount = 0;
        for (int i = 0; i < span.Length; i++)
        {
            uint key = span[i];
            if (key <= ushort.MaxValue)
            {
                shortCount++;
            }
            else
            {
                count++;
            }
        }
        ushort[] ushorts = new ushort[shortCount];
        uint[] uints = new uint[count];
        FlagsBuilder flagsBuilder = new(span.Length);
        count = 0;
        shortCount = 0;
        for (int i = 0; i < span.Length; i++)
        {
            uint key = span[i];
            if (key <= ushort.MaxValue)
            {
                ushorts[shortCount++] = (ushort)key;
                flagsBuilder.Set(i, true);
            }
            else
            {
                uints[count++] = key;
                flagsBuilder.Set(i, false);
            }
        }
        Keys = uints;
        ShortKeys = ushorts;
        Flags = flagsBuilder.Flags.ToArray();
    }

    public CompactValueKeys(ReadOnlyMemory<uint> keys, ReadOnlyMemory<ushort> shortKeys, ReadOnlyMemory<byte> flags)
    {
        Keys = keys;
        ShortKeys = shortKeys;
        Flags = flags;
    }

    public IEnumerable<uint> GetAsUints()
    {
        FlagsReader flagsReader = new(Flags);
        int totalLength = Keys.Length + ShortKeys.Length;
        int shortIndex = 0;
        int index = 0;
        for (int i = 0; i < totalLength; i++)
        {
            bool isShort = flagsReader.Read();
            if (isShort)
            {
                yield return ShortKeys.Span[shortIndex++];
            }
            else
            {
                yield return Keys.Span[index++];
            }
        }
    }
}