namespace Tests;

public class CachedDocumentTests
{
    [Fact]
    public void CachedDocument_IteratesFastYo()
    {

    }
}

public class CachedDocument
{
    public int PathSetKey {get;set;}
    public int ValueCount {get;set;}
    public byte[] ValueFlags {get;set;}
    public short[] ValueIndexes {get;set;}
    public int[] ValueRefs {get;set;}
}