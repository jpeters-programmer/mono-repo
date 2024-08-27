namespace Nexus.Core;

/// <summary>
/// Represents Memory associated with a token
/// </summary>
public struct TokenMemory : IEquatable<TokenMemory>
{
    public readonly ReadOnlyMemory<byte> Memory;

    public TokenMemory(ReadOnlyMemory<byte> memory)
    {
        Memory = memory;
    }


    public bool Equals(TokenMemory other)
    {
        if (other.Memory.Length != Memory.Length)
            return false;

        return other.Memory.Span.SequenceEqual(Memory.Span);
    }

    public override int GetHashCode()
    {
        if (Memory.Length == 0)
            return 0;

        int hash = 17;
        foreach (byte b in Memory.Span)
            hash = hash * 31 + b;
        
        return hash;
    }

    public static implicit operator TokenMemory(ReadOnlyMemory<byte> value) => new(value);
    public static implicit operator TokenMemory(byte[] value) => new(value);

}


