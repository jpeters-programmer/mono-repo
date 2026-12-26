
using System.Collections;
using System.Globalization;
using System.Text.Json;
using Nexus.Core;

namespace Experiments;

/// <summary>
/// Each array, in addition to their length, is flagged as either using a single type or a type per entry
/// This allows for a lot of flexibility with relatively little overhead (one bit per array)
/// </summary>
public class Document4
{
    public required uint[] PathSets { get; set; }
    public required ushort[] ArrayLengths { get; set; }
    public required byte[] ArrayFlags { get; set; }
    public required ushort[] ShortValueKeys { get; set; }
    public required uint[] ValueKeys { get; set; }
    public required byte[] ValueTypeFlags { get; set; }
    public required byte[] PackedNumbers { get; set; }
}

public class Document4Serializer
{
    public static IEnumerable<ReadOnlyMemory<byte>> ToJson(Document4 doc)
    {
        FlagsReader valueIsShort = new FlagsReader(doc.ValueTypeFlags);
        Reader<uint> pathSetsIterator = new Reader<uint>(doc.PathSets);
        PackedNumbersReader packedNumbersReader = new PackedNumbersReader(doc.PackedNumbers);
        
        int valueKeyIndex = 0;
        int shortValueKeyIndex = 0;

        Reader<uint>? pathKeysIterator = GetNextPathKeys(pathSetsIterator);

        Stack<Reader<uint>> pathKeysIteratorStack = new Stack<Reader<uint>>();
        pathKeysIteratorStack.Push(pathKeysIterator);

        //length and hasVariants flag
        var arraysReader = new FlaggedListReader<ushort>(doc.ArrayLengths, doc.ArrayFlags);


        while (pathKeysIteratorStack.TryPop(out pathKeysIterator))
        {
            while (pathKeysIterator.TryRead(out uint pathKey))
            {
                var path = Document4Cache.Instance.pathLookup[pathKey];
                yield return path.Memory;

                if (path.FollowedBy == FollowedBy.Object)
                {
                    yield return new([(byte)':', (byte)'{']);
                    pathKeysIteratorStack.Push(pathKeysIterator);
                    pathKeysIterator = GetNextPathKeys(pathSetsIterator);
                }
                else if (path.FollowedBy == FollowedBy.Array)
                {
                    yield return new([(byte)':', (byte)'[']);
                    var arrayInfo = arraysReader.Read();
                                
                   

                }
                else if (path.FollowedBy == FollowedBy.Value)
                {
                    yield return new([(byte)':']);
                    yield return IterateValue(doc, valueIsShort, packedNumbersReader, ref valueKeyIndex, ref shortValueKeyIndex);
                }
            }

            //after reading all the path keys, we need to close the object
            yield return new([(byte)'}']);

        }

        static Reader<uint> GetNextPathKeys(Reader<uint> pathSetsIterator)
        {
            var pathSetKey = pathSetsIterator.Read();
            var pathSet = Document4Cache.Instance.pathSetLookup[pathSetKey];
            var pathKeysIterator = new Reader<uint>(pathSet.ToArray());
            return pathKeysIterator;
        }
    }

    private static ReadOnlyMemory<byte> IterateValue(Document4 doc, FlagsReader valueIsShort, PackedNumbersReader packedNumbersReader, ref int valueKeyIndex, ref int shortValueKeyIndex)
    {
        if (valueIsShort.Read())
        {
            var shortValueKey = doc.ShortValueKeys[shortValueKeyIndex++];
            if (shortValueKey == Document4Cache.PACKED_REF)
            {
                var packedNumber = packedNumbersReader.Read();
                return packedNumber.Span.ToArray();
            }
            else if (shortValueKey == Document4Cache.TRUE_REF)
            {
                return Document4Cache.TRUE;
            }
            else if (shortValueKey == Document4Cache.FALSE_REF)
            {
                return Document4Cache.FALSE;
            }
            else if (shortValueKey == Document4Cache.NULL_REF)
            {
                return Document4Cache.NULL;
            }
            else
            {
                var value = Document4Cache.Instance.shortValueLookup[shortValueKey];
                return value.Memory;
            }
        }
        else
        {
            var valueKey = doc.ValueKeys[valueKeyIndex++];
            var value = Document4Cache.Instance.valueLookup[valueKey];
            return value.Memory;
        }
    }
}



public class Reader<T> where T : struct
{
    private int index = 0;
    private readonly T[] array;

    public Reader(T[] array)
    {
        this.array = array;
    }

    public bool TryRead(out T value)
    {
        if (index < array.Length)
        {
            value = array[index];
            index++;
            return true;
        }
        value = default;
        return false;
    }

    public T Read()
    {
        return array[index++];
    }
    public int QuantityRead => index;
}
