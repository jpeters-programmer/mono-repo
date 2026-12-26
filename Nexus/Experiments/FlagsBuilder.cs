using System.Runtime.InteropServices;

namespace Experiments;

public class FlagsBuilder
{
    /// <summary>
    /// Creates a new instance of this class
    /// </summary>
    /// <param name="size">The number of bits to hold</param>
    public FlagsBuilder(int size)
    {
        flags = new(size / 8);
    }
    public FlagsBuilder()
    {
        flags = [];
    }
    private readonly List<byte> flags;
    public IReadOnlyList<byte> Flags => flags;
    private ushort count;
    public void Add(bool flag)
    {
        count++;
        if (flags.Count * 8 < count)
        {
            flags.Add(0);
        }

        int bitToWrite = flags.Count * 8 - count;
        flags[^1] = BitUtils.SetBit(flags[^1], bitToWrite, flag);
    }

    public void Set(int index, bool flag)
    {
        int byteIndex = index / 8;
        int bitToWrite = index % 8;
        flags[byteIndex] = BitUtils.SetBit(flags[byteIndex], bitToWrite, flag);
    }
}

public class FlagsReader
{
    private readonly ReadOnlyMemory<byte> flags;
    private ushort index = 0;
    public FlagsReader(ReadOnlyMemory<byte> flags)
    {
        this.flags = flags;
    }

    public bool Read()
    {
        int byteIndex = index / 8;
        int bitToRead = index % 8;
        index++;
        return BitUtils.GetBit(flags.Span[byteIndex], bitToRead);
    }
}

