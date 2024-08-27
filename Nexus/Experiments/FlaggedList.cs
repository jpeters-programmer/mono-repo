using System.Runtime.InteropServices;

namespace Experiments;

public class FlaggedList<T> where T : notnull
{
    private readonly List<T> list;
    private readonly List<byte> flags;

    public FlaggedList(IEnumerable<T> list, IEnumerable<byte> flags)
    {
        this.list = list.ToList();
        this.flags = flags.ToList();
    }

    public FlaggedList()
    {
        list = [];
        flags = [];
    }

    public IReadOnlyList<T> List => list;
    public IReadOnlyList<byte> Flags => flags;

    public void Add(T item, bool flag)
    {
        list.Add(item);
        if (flags.Count * 8 < list.Count)
        {
            flags.Add(0);
        }

        int bitToWrite = flags.Count * 8 - list.Count;
        flags[^1] = BitUtils.SetBit(flags[^1], bitToWrite, flag);
    }

    public void Set(int index, T value, bool flag)
    {
        list[index] = value;
        int byteIndex = index / 8;
        int bitToWrite = index % 8;
        flags[byteIndex] = BitUtils.SetBit(flags[byteIndex], bitToWrite, flag);
    }

    public (T value, bool flag) Get(int index)
    {
        int byteIndex = index / 8;
        int bitToWrite = index % 8;
        return (list[index], BitUtils.GetBit(flags[byteIndex], bitToWrite));
    }
}

public class FlaggedListReader<T> where T : notnull
{
    private readonly byte[] flags;
    private readonly T[] list;
    private ushort index = 0;
    public FlaggedListReader(T[] list, byte[] flags)
    {
        this.list = list;
        this.flags = flags;
    }

    public (T value, bool flag) Read()
    {
        int byteIndex = index / 8;
        int bitToRead = index % 8;
        index++;
        return (list[index], BitUtils.GetBit(flags[byteIndex], bitToRead));
    }
}
