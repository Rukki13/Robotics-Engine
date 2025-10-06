using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Analytics;
using static UnityEngine.Networking.UnityWebRequest;

public class ProgramVariable {
    public RobotProgram program;
    public string name;
    public Type type;
    public object value;


    public void Serialize(JsonTextWriter writer) {
        writer.WriteStartObject();
        writer.WritePropertyName("name");
        writer.WriteValue(name);
        writer.WritePropertyName("type");
        writer.WriteValue(type.FullName);
        writer.WriteEndObject();
    }
    public static ProgramVariable Deserialize(JsonTextReader reader, RobotProgram program) {
        var result = new ProgramVariable();
        result.program = program;
        if (reader.TokenType != JsonToken.StartObject) { throw new Exception("Expected StartObject"); }
        reader.Read();

        result.name = SerializationUtility.ReadProperty<string>("name", reader);
        result.type = SerializationUtility.FindType(SerializationUtility.ReadProperty<string>("type", reader));


        if (reader.TokenType != JsonToken.EndObject) { throw new Exception("Expected EndObject"); }
        reader.Read();
        return result;
    }
}

public class ReturnValueHandle {
    public object value;
}
[Serializable]
public class RobotProgramInfo {
    public string name;
}

[Serializable]
public class RobotProgram : ProgramInstruction {
    public string name;
    public RobotConrigurationRoot configuration;
    public List<ProgramVariable> localVariables = new List<ProgramVariable>();
    public List<RobotSubProgram> subPrograms = new List<RobotSubProgram>();

   
    //public static IEnumerator EvaluateCustomCoroutine(IEnumerator itterator, ReturnValueHandle returnValue = null) {
    //    object result = null;
    //    while (itterator.MoveNext()) {
    //        Debug.Log("Move Next" + result);
    //        result = itterator.Current;
    //        yield return result;
    //    }
    //    if(returnValue != null) {
    //        returnValue.value = result;
    //    }
    //}
    //public IEnumerator Execute(RobotConrigurationRoot configuration) {
    //    this.configuration = configuration;
    //    for (int i = 0; i < subPrograms.Count; i++) {
    //        yield return subPrograms[i].Execute();
    //    }
    //}

    protected override object Execute() {

        object returnVal = null;
        for (int i = 0; i < subPrograms.Count; i++) {
            returnVal = subPrograms[i].ExecuteInstruction();
        }
        return returnVal;
    }



    public string Serialize() {
        using (System.IO.TextWriter twriter = new System.IO.StringWriter()) {
            using (JsonTextWriter writer = new JsonTextWriter(twriter)) {
                Serialize(writer);
            }
            return twriter.ToString();
        }
    }
    public void Serialize(JsonTextWriter writer) {
        writer.WriteStartObject();
        writer.WritePropertyName("name");
        writer.WriteValue(name);

        writer.WritePropertyName("localVariables");
        writer.WriteStartArray();
        for (int i = 0; i < localVariables.Count; i++) {
            localVariables[i].Serialize(writer);
        }
        writer.WriteEndArray();
        writer.WritePropertyName("subPrograms");

        writer.WriteStartArray();
        for (int i = 0; i < subPrograms.Count; i++) {
            subPrograms[i].Serialize(writer);
        }
        writer.WriteEndArray();
        
        writer.WriteEndObject();
    }

    public static RobotProgram Deserialize(string serialized) {
        using (System.IO.TextReader treader = new System.IO.StringReader(serialized)) {
            using (JsonTextReader reader = new JsonTextReader(treader)) {
                reader.Read();
                return RobotProgram.Deserialize(reader);
            }
        }
    }
    public static RobotProgram Deserialize(JsonTextReader reader) {
        var result = new RobotProgram();

        if(reader.TokenType != JsonToken.StartObject) { throw new Exception("Expected StartObject"); }
        reader.Read();
        if(SerializationUtility.TryReadReadPropertyName("name", reader)) {
            result.name = SerializationUtility.ReadProperty<string>("name", reader);
        }
        SerializationUtility.ReadArray("localVariables", reader, delegate () {
            result.localVariables.Add(ProgramVariable.Deserialize(reader, result));
        });
        SerializationUtility.ReadArray("subPrograms", reader, delegate () {
            result.subPrograms.Add(RobotSubProgram.Deserialize(reader, result));
        });


        if (reader.TokenType != JsonToken.EndObject) { throw new Exception("Expected EndObject"); }
        reader.Read();
        return result;
    }

}
