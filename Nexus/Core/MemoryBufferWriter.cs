using System.Buffers;

namespace Nexus.Core;

public class MemoryBufferWriter : IBufferWriter<byte>
{
    private Memory<byte> _buffer;
    private int _index;


    public MemoryBufferWriter(int initialCapacity = 24)
    {
        _buffer = new Memory<byte>(new byte[initialCapacity]);
        _index = 0;
    }


    public void Advance(int count)
    {
        if (count < 0 || _index + count > _buffer.Length)
        {
            throw new InvalidOperationException("Cannot advance past the end of the buffer");
        }


        _index += count;
    }


    public Memory<byte> GetMemory(int sizeHint = 0)
    {
        EnsureCapacity(sizeHint);
        return _buffer[_index..];
    }


    public Span<byte> GetSpan(int sizeHint = 0)
    {
        EnsureCapacity(sizeHint);
        return _buffer.Span[_index..];
    }


    private void EnsureCapacity(int sizeHint)
    {
        if (sizeHint < 0)
        {
            throw new ArgumentException("Size hint cannot be negative", nameof(sizeHint));
        }


        if (sizeHint == 0)
        {
            sizeHint = 1;
        }


        if (_index + sizeHint > _buffer.Length)
        {
            int newSize = Math.Max(_index + sizeHint, _buffer.Length * 2);
            Memory<byte> newBuffer = new Memory<byte>(new byte[newSize]);
            _buffer.Slice(0, _index).CopyTo(newBuffer);
            _buffer = newBuffer;
        }
    }


    public Memory<byte> WrittenMemory => _buffer.Slice(0, _index);


    public int WrittenCount => _index;
}




