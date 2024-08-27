namespace Experiments;

public record struct Path(ReadOnlyMemory<byte> Memory, FollowedBy FollowedBy)
{
    public bool Equals(Path other)
    {
        if (other.FollowedBy != FollowedBy || other.Memory.Length != Memory.Length)
            return false;

        return other.Memory.Span.SequenceEqual(Memory.Span);
    }

    public override int GetHashCode()
    {
        if (Memory.Length == 0)
            return 0;

        int hash = 17;
        hash = hash * 31 + (int)FollowedBy;

        foreach (byte b in Memory.Span)
            hash = hash * 31 + b;

        return hash;
    }
};

