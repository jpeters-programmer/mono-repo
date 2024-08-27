namespace Experiments;

public class BitUtils
{
    public static byte SetBit(byte value, int position, bool bitValue)
    {
        if (bitValue)
        {
            // Set the bit at the given position to 1
            value |= (byte)(1 << position);
        }
        else
        {
            // Set the bit at the given position to 0
            value &= (byte)~(1 << position);
        }

        return value;
    }

    public static bool GetBit(byte value, int position)
    {
        // Shift the desired bit to the least significant bit position and mask out all other bits
        return (value & (1 << position)) != 0;
    }
}

