using System.Buffers;
using System.Text;
using System.Text.Json;
using Nexus.Core;

namespace Experiments;

public partial class Document4Builder
{
    /*
    what we want to do in the end is create a Document4 from a stream of json tokens
    you will need to track all open arrays to count their length, and to determine if every object/value inside is of the same type (pathset)
    */
    private readonly Stack<OpenArrayMeta> OpenArrays = [];
    private readonly Stack<OpenObjectMeta> OpenObjects = [];
    private readonly FlaggedList<ushort> arrayLengthAndFlags = new();
    private readonly List<uint> valueRefs = [];
    private readonly List<ushort> shortValueRefs = [];
    private readonly List<RepetitiveList<uint>> pathSets = [];
    private readonly FlagsBuilder valueTypeFlags = new();
    
    private uint rootPathset;
    private readonly PackedNumbersCollector packedNumbersCollector = new();
    private byte[] lastPath = null!;

    public Document4 Build()
    {
        return new()
        {
            PathSets = GetPathSets().ToArray(),
            ArrayLengths = arrayLengthAndFlags.List.ToArray(),
            ArrayFlags = arrayLengthAndFlags.Flags.ToArray(),
            ShortValueKeys = shortValueRefs.ToArray(),
            ValueKeys = valueRefs.ToArray(),
            ValueTypeFlags = valueTypeFlags.Flags.ToArray(),
            PackedNumbers = packedNumbersCollector.GetPacked2()
        };

        IEnumerable<uint> GetPathSets()
        {
            yield return rootPathset;
            foreach (var list in pathSets)
            {
                foreach (var item in list.GetValues())
                {
                    yield return item;
                }
            }
        }
    }

    public void ReadToken(byte[] token, TokenType type)
    {
        if (!Document4Cache.Instance.valueShortKeyLookup.TryGetValue(token, out var index))
        {
            Document4Cache.Instance.valueShortKeyLookup[token] = index;
        }

        if (type == TokenType.StartObject)
        {
            //track open object
            OpenObjects.Push(new OpenObjectMeta());

            AddPath(type);
        }
        else if (type == TokenType.EndObject)
        {
            //pop object meta from stack, get or add the pathset
            var om = OpenObjects.Pop();
            //by default we should maybe check this against the pathSets already in the array (if we are in one)
            if (!Document4Cache.Instance.pathSetKeyLookup.TryGetValue(om.PathTokens, out var key))
            {
                key = (uint)Document4Cache.Instance.pathSetKeyLookup.Count;
                Document4Cache.Instance.pathSetKeyLookup[om.PathTokens] = key;
                Document4Cache.Instance.pathSetLookup[key] = om.PathTokens;
            }
            //if there is an array set the pathset - this is actually a problem, if we are in an array->object->object, the sub object path will get set
            if (OpenArrays.TryPeek(out var oa))
            {
                oa.Length++;
                oa.PathSets.Add(key);
            }
            else
            {
                rootPathset = key;
            }
        }
        else if (type == TokenType.StartArray)
        {
            OpenArrays.Push(new OpenArrayMeta());
            arrayLengthAndFlags.Add(0, false);
            pathSets.Add(new());

            AddPath(type);
        }
        else if (type == TokenType.EndArray)
        {
            var oa = OpenArrays.Pop();
            arrayLengthAndFlags.Set(OpenArrays.Count, (ushort)oa.Length, oa.PathSets.HasVariants);
            pathSets[OpenArrays.Count] = oa.PathSets;
        }
        else if (type == TokenType.PropertyName)
        {
            lastPath = token;
        }
        else if (type == TokenType.String)
        {
            if (!Document4Cache.Instance.valueShortKeyLookup.TryGetValue(token, out var coreKey))
            {
                if (!Document4Cache.Instance.valueKeyLookup.TryGetValue(token, out var key))
                {
                    key = (uint)Document4Cache.Instance.valueKeyLookup.Count;
                    Document4Cache.Instance.valueKeyLookup.Add(token, key);
                }
                valueRefs.Add(key);
                valueTypeFlags.Add(false);
            }
            else
            {
                shortValueRefs.Add(coreKey);
                valueTypeFlags.Add(true);
            }

            AddPath(type);
        }
        else if (type == TokenType.Number)
        {
            //get number
            PackedNumber pn = new(token);
            //check if it requires packing
            var (left, right) = pn.PackedType.GetComponentSizes();
            var shouldPack = (left, right) switch
            {
                ( < 4, 0) => true,
                _ => false
            };
            if (shouldPack)
            {
                //pack if yes
                packedNumbersCollector.Add(pn);
                shortValueRefs.Add(Document4Cache.PACKED_REF);
                valueTypeFlags.Add(true);
            }
            else
            {
                if (!Document4Cache.Instance.valueShortKeyLookup.TryGetValue(token, out var coreKey))
                {
                    if (!Document4Cache.Instance.valueKeyLookup.TryGetValue(token, out var key))
                    {
                        key = (uint)Document4Cache.Instance.valueKeyLookup.Count;
                        Document4Cache.Instance.valueKeyLookup.Add(token, key);
                    }
                    valueRefs.Add(key);
                    valueTypeFlags.Add(false);
                }
                else
                {
                    shortValueRefs.Add(coreKey);
                    valueTypeFlags.Add(true);
                }
                AddPath(FollowedBy.Token);
            }
        }
        else if (type == TokenType.False)
        {
            AddPath(type);
            shortValueRefs.Add(Document4Cache.FALSE_REF);
        }
        else if (type == TokenType.True)
        {
            AddPath(type);
            shortValueRefs.Add(Document4Cache.TRUE_REF);
        }
        else if (type == TokenType.Null)
        {
            AddPath(type);
            shortValueRefs.Add(Document4Cache.NULL_REF);
        }
    }

    private void AddPath(TokenType afterPathTokenType)
    {
        //we don't handle number here, as it can followed by either be a token or a packed number
        var path = new Path(lastPath, afterPathTokenType switch
        {
            TokenType.StartObject => FollowedBy.Object,
            TokenType.StartArray => FollowedBy.Array,
            TokenType.String => FollowedBy.QuotedToken,
            TokenType.True => FollowedBy.Token,
            TokenType.False => FollowedBy.Token,
            TokenType.Null => FollowedBy.Token,
            _ => throw new ArgumentOutOfRangeException(nameof(afterPathTokenType))
        });
        AddPath(path);
    }

    private void AddPath(Path path)
    {
        if (!Document4Cache.Instance.pathKeyLookup.TryGetValue(path, out var key))
        {
            key = (uint)Document4Cache.Instance.pathKeyLookup.Count;
            Document4Cache.Instance.pathKeyLookup.Add(path, key);
        }
        OpenObjects.Peek().PathTokens.Add(key);
    }

    private void AddPath(FollowedBy followedBy)
    {
        var path = new Path(lastPath, followedBy);
        AddPath(path);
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
            if (reader.HasValueSequence)
            {
                ReadToken(reader.ValueSequence.ToArray(), (TokenType)reader.TokenType);
            }
            else
            {
                ReadToken(reader.ValueSpan.ToArray(), (TokenType)reader.TokenType);
            }
        }
    }


}

public class TraversalState
{
    private readonly List<Structure> jsonStructures = new(10);
    private readonly List<int> arrayLengths = [];
    private readonly List<List<uint>> objectFields = [];
    private readonly List<uint> objectFieldSets = [];
    private readonly List<uint> valueKeys = [];
    private readonly PackedNumbersCollector packedNumbersCollector = new();
    private ReadOnlyMemory<byte> lastField;
    public int Depth => jsonStructures.Count;
   
    public Structure GetStructure(int up = 0) => jsonStructures[^(up+1)];
    public List<uint> GetObjectFields() => objectFields[^1];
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
            FinishAddField(FollowedBy.Object);
        }

        jsonStructures.Add(Structure.Array);
        arrayLengths.Add(0);
    }

    public void EndArray()
    {
        jsonStructures.RemoveAt(jsonStructures.Count - 1);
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
            FinishAddField(FollowedBy.Object);
        }

        jsonStructures.Add(Structure.Object);
        objectFields.Add([]);
    }

    public void EndObject()
    {
        jsonStructures.RemoveAt(jsonStructures.Count - 1);
        //convert fields to fieldset
        var fields = objectFields[^1];
        uint pathSet =  Document4Cache.Instance.GetOrCreatePathset(fields);
        objectFieldSets.Add(pathSet);
        //remove fields
        objectFields.RemoveAt(objectFields.Count - 1);
    }

    public void AddField(ReadOnlyMemory<byte> bytes)
    {
        lastField = bytes;
    }

    public void AddValue(ReadOnlyMemory<byte> value, ValueType valueType)
    {
        var structure = GetStructure();
        if (structure == Structure.Property)
        {
            FinishAddField(FollowedBy.Token);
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
    }

    private void FinishAddField(FollowedBy followedBy)
    {
        uint fieldKey = Document4Cache.Instance.GetOrCreateField(lastField, followedBy);
        GetObjectFields().Add(fieldKey);
    }

    public void AddNull() => AddKnown(Document4Cache.NULL_REF);

    public void AddTrue() => AddKnown(Document4Cache.TRUE_REF);

    public void AddFalse() => AddKnown(Document4Cache.FALSE_REF);

    private void AddKnown(ushort key)
    {
        if (GetStructure() == Structure.Array)
            arrayLengths[^1]++;
        
        valueKeys.Add(key);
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

