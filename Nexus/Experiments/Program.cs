
using System.Diagnostics;
using Experiments;

List<int> items = [1,2,3,4];
int index = 0;
var value = items[index++];


Stopwatch stopwatch = Stopwatch.StartNew();

string json = """
{
    "id" : 1,
    "items" : [
        {
            "id" : 2,
            "items" : [
                {
                "id" : 3,
                "items" : []
                }
            ]
        },
        {
            "id" : 4,
            "items" : [
                {"id": 5},
                {"id": 6}
            ]
        }
    ]
}
""";

Document4Builder document4Builder = new();
document4Builder.ReadJson(json);

Document4 document4 = document4Builder.Build();

var json2 = Document4Serializer.ToJson(document4).AsString();

Console.WriteLine("goodbye");

// Document1 doc1 = ConvertToDocument1(json);
// Document2 doc2 = ConvertToDocument2(json);
// Document3 doc3 = ConvertToDocument3(json);

// Document3 ConvertToDocument3(string json)
// {
//     //faked
//     //16 keysz
//     Document3 res = new() {
//       ObjectPathSet = [1,1,1,1,2,2],
//       ArrayLengths = [2,1,0,2],  //even though the last two items have no array we specify a length to keep the structure consistent
//       CoreValueKeys = [1,2,3,4,5,6],
//       ValueKeys = [],
//       ValueFlags = []
//     };

//     return res;
// }

// Document1 ConvertToDocument1(string json)
// {
//     //faked

//     //13 keys
//     Document1 res = new() {
//       PathSetKey = 1,
//       ArrayLengths = [2,1,0,2,0,0],  //even though the last two items have no array we specify a length to keep the structure consistent
//       CoreValueKeys = [1,2,3,4,5,6],
//       ValueKeys = [],
//       ValueFlags = []
//     };

//     return res;
// }

// Document2 ConvertToDocument2(string json)
// {
//     //faked
//     //10 = object opening
//     //11 = array opener
//     //12 = id
//     //13 = items
//     //15 array close
//     //16 object close
//     //rest are sequential

//     //36 keys
//     Document2 res = new() 
//     {
//         CoreKeys = [10,
//             12, 1,
//             13, 11,
//                 10,
//                     12,2,
//                     13,11,
//                         10,
//                         12, 3,
//                         13,11,15,
//                         16,
//                     15,
//                 16, 
//                 10,
//                     12,4,
//                     13,11,
//                         10,12,5,16,
//                         10,12,6,16,
//                     15,
//                 16,
//             15,
//         16]
//     };
//     return res;
// }

// /// <summary>
// /// This presumes a consistent structure type within arrays
// /// </summary>
// public class Document1
// {
//     public int PathSetKey { get; set; }
//     public int[] ArrayLengths { get; set; }
//     public short[] CoreValueKeys { get; set; }
//     public int[] ValueKeys { get; set; }
//     public byte[] ValueFlags {get;set;}
// }

// /// <summary>
// /// Like document 1, but has pathset at each object encounter within an array, to allow any type of object within
// /// </summary>
// public class Document3
// {
//     public int[] ObjectPathSet {get;set;}
//     public int[] ArrayLengths { get; set; }
//     public short[] CoreValueKeys { get; set; }
//     public int[] ValueKeys { get; set; }
//     public byte[] ValueFlags {get;set;}
// }

// /// <summary>
// /// Simple, flexible, but so far bigger
// /// </summary>
// public class Document2
// {
//     public short[] CoreKeys {get;set;}
//     public int[] Keys {get;set;}
//     public byte[] KeyFlags {get;set;}
// }



// public record struct PathSegment(string Segment, FollowedBy Type)
// {
   
// }

// public enum FollowedBy : byte
// {
//     Value,
//     Object,
//     Array
// }