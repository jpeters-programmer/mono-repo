namespace Experiments;

public enum TokenType : byte
{
    //
        // Summary:
        //     There is no value (as distinct from System.Text.Json.JsonTokenType.Null). This
        //     is the default token type if no data has been read by the System.Text.Json.Utf8JsonReader.
        None = 0,
        //
        // Summary:
        //     The token type is the start of a JSON object.
        StartObject = 1,
        //
        // Summary:
        //     The token type is the end of a JSON object.
        EndObject = 2,
        //
        // Summary:
        //     The token type is the start of a JSON array.
        StartArray = 3,
        //
        // Summary:
        //     The token type is the end of a JSON array.
        EndArray = 4,
        //
        // Summary:
        //     The token type is a JSON property name.
        PropertyName = 5,
       
        //
        // Summary:
        //     The token type is a JSON string.
        String = 7,
        //
        // Summary:
        //     The token type is a JSON number.
        Number = 8,
        //
        // Summary:
        //     The token type is the JSON literal true.
        True = 9,
        //
        // Summary:
        //     The token type is the JSON literal false.
        False = 10,
        //
        // Summary:
        //     The token type is the JSON literal null.
        Null = 11

}

