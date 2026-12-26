using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Experiments;

public class RepetitiveList<T> where T : notnull
{
    Repitition first;
    
    private List<Repitition>? values;
    public IEnumerable<T> GetValues()
    {
        if (first == default)
        {
            yield break;
        }

        for (int j = 0; j < first.Count; j++)
        {
            yield return first.Value;
        }

        if (HasVariants)
        {
            for (int i = 0; i < values.Count; i++)
            {
                int c = values[i].Count;
                for (int k = 0; k < c; k++)
                {
                    yield return values[i].Value;
                }
            }
        }
    }
    public void Add(T value)
    {
        if (first == default)
        {
            first = new(value, 1);
            return;
        }

        if (values == null)
        {
            if (value.Equals(first.Value))
            {
                first.Count += 1;
                return;
            }

            values = new(2)
            {
                new(value, 1)
            };
            return;
        }

        var last = values[^1];
        if (last.Value.Equals(value))
        {
            last.Count++;
            values[^1] = last;
            return;
        }

        values.Add(new(value, 1));
    }

    [MemberNotNullWhen(true, nameof(values))]
    public bool HasVariants => values?.Count > 0;

    record struct Repitition(T Value, short Count);
}

