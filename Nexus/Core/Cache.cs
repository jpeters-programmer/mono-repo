using Nexus.Core;

public static class Cache
{
    private static readonly Dictionary<TokenMemory, ValueKey> ValueKeyLookup = new();
    
    private static readonly Dictionary<ValueKey, TokenMemory> ValueLookup = new();
    private static readonly Dictionary<TokenMemory, PathKey> PathKeyLookup = new();
    private static readonly Dictionary<PathKey, TokenMemory> PathLookup = new();
    private static readonly Dictionary<ReadOnlyMemory<int>, PathSetKey> PathSetKeyLookup = new();
    private static readonly Dictionary<PathSetKey, ReadOnlyMemory<int>> PathSetLookup = new();

    public static bool TryGetValueKey(in TokenMemory tokenMemory, out ValueKey key) => ValueKeyLookup.TryGetValue(tokenMemory, out key);
    public static void AddValueKey(in TokenMemory tokenMemory, ValueKey key) {
        ValueKeyLookup.Add(tokenMemory, key);
        ValueLookup.Add(key, tokenMemory);
    }
    public static bool TryGetValue(in ValueKey key, out TokenMemory value) => ValueLookup.TryGetValue(key, out value);
    public static bool TryGetPathKey(in TokenMemory path, out PathKey pathKey) => PathKeyLookup.TryGetValue(path, out pathKey);
    public static void AddPathKey(in TokenMemory tokenMemory, PathKey key) {
        PathKeyLookup.Add(tokenMemory, key);
        PathLookup.Add(key, tokenMemory);
    }
    public static bool TryGetPath(in PathKey pathKey, out TokenMemory value) => PathLookup.TryGetValue(pathKey, out value);
    public static bool TryGetPathSetKey(in ReadOnlyMemory<int> path, out PathSetKey pathSetKey) => PathSetKeyLookup.TryGetValue(path, out pathSetKey);
    public static void AddPathSetKey(in ReadOnlyMemory<int> path, PathSetKey key) {
        PathSetKeyLookup.Add(path, key);
        PathSetLookup.Add(key, path);
    }
    public static bool TryGetPathSet(in PathSetKey pathSetKey, out ReadOnlyMemory<int> value) => PathSetLookup.TryGetValue(pathSetKey, out value);
}