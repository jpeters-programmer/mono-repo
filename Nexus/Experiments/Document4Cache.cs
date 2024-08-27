using Nexus.Core;

namespace Experiments;

public class Document4Cache
{
    //inverse lookups
    public readonly Dictionary<TokenMemory, ushort> valueShortKeyLookup = [];
    public readonly Dictionary<TokenMemory, uint> valueKeyLookup = [];
    public readonly Dictionary<Path, uint> pathKeyLookup = [];
    public readonly Dictionary<List<uint>, uint> pathSetKeyLookup = new()
    {
    { new List<uint> {}, 0}
    };

    //lookups
    public readonly Dictionary<ushort, TokenMemory> shortValueLookup = [];
    public readonly Dictionary<uint, TokenMemory> valueLookup = [];
    public readonly Dictionary<ushort, Path> shortPathLookup = [];
    public readonly Dictionary<uint, Path> pathLookup = [];
    public readonly Dictionary<uint, List<uint>> pathSetLookup = new() {{0, new List<uint>()}};
    public const ushort PACKED_REF = 0;
    public const ushort FALSE_REF = 1;
    public const ushort TRUE_REF = 2;
    public const ushort NULL_REF = 3;
    public static Document4Cache Instance {get;} = new();
    public static ReadOnlyMemory<byte> TRUE { get; internal set; } = "true"u8.ToArray();
    public static ReadOnlyMemory<byte> FALSE { get; internal set; } = "false"u8.ToArray();
    public static ReadOnlyMemory<byte> NULL { get; internal set; } = "null"u8.ToArray();

    internal uint GetOrCreatePathset(List<uint> fields)
    {
        throw new NotImplementedException();
    }

    internal uint GetOrCreateField(ReadOnlyMemory<byte> bytes, FollowedBy followedBy)
    {
        throw new NotImplementedException();
    }

    internal uint GetOrCreateValueKey(ReadOnlyMemory<byte> value)
    {
        throw new NotImplementedException();
    }
}
