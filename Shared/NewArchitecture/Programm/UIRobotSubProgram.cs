using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.WSA;

public class UIRobotSubProgram : MonoBehaviour
{
    public TMPro.TMP_Text title;
    public UIProgramParameter functions;

    public void Initialize() {
        functions.Initialize(typeof(List<ProgramFunction>), "");

    }

    public RobotSubProgram Pack() {

        RobotSubProgram subProgram = new RobotSubProgram();
        subProgram.name = title.text;
        for (int i = 0; i < functions.holder.childCount; i++) {
            subProgram.functions.Add(functions.holder.GetChild(i).GetComponent<UIProgramBlock>().Pack() as ProgramFunction);
        }

        return subProgram;
    }

    public void Unpack(RobotSubProgram subProgram) {
        title.text = subProgram.name;
        functions.Initialize(typeof(List<ProgramFunction>), "");
        for (int i = 0; i < subProgram.functions.Count; i++) {
            ProgramEditor.main.CreateBlock(subProgram.functions[i].method, functions.holder).Unpack(subProgram.functions[i]);
        }
    }

}

public class RobotSubProgram : ProgramInstruction {
    public RobotProgram program;
    public string name;
    public List<ProgramFunction> functions = new List<ProgramFunction>();

    //public IEnumerator Execute() {
    //    for (int i = 0; i < functions.Count; i++) {
    //        yield return functions[i].Execute();
    //    }
    //}
    protected override object Execute() {
        object returnVal = null;
        for (int i = 0; i < functions.Count; i++) {
            returnVal = functions[i].ExecuteInstruction();
        }
        return returnVal;
    }

    public static RobotSubProgram Deserialize(JsonTextReader reader, RobotProgram program) {
        var result = new RobotSubProgram();
        result.program = program;
        if (reader.TokenType != JsonToken.StartObject) { throw new Exception("Expected StartObject"); }
        reader.Read();

        result.name = SerializationUtility.ReadProperty<string>("name", reader);

        SerializationUtility.ReadArray("commands", reader, delegate () {
            result.functions.Add(ProgramFunction.Deserialize(reader, program));

        });
        if (reader.TokenType != JsonToken.EndObject) { throw new Exception("Expected EndObject"); }
        reader.Read();
        return result;
    }
    public void Serialize(JsonTextWriter writer) {
        writer.WriteStartObject();
        writer.WritePropertyName("name");
        writer.WriteValue(name);

        writer.WritePropertyName("commands");
        writer.WriteStartArray();
        for (int i = 0; i < functions.Count; i++) {
            functions[i].Serialize(writer);
        }
        writer.WriteEndArray();
        writer.WriteEndObject();

    }
}
