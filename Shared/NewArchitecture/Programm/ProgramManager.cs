using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

//public class ProgramManager : MonoBehaviour
//{
//    public static ProgramManager main;
//
//
//    public List<RobotProgramInfo> programInfos = new List<RobotProgramInfo>();
//
//
//
//
//    [Header("DEBUG")]
//    public string DEBUG_SerializedProgram;
//
//
//    public RobotProgram program;
//    public Transform configuration;
//    public string DEBUG_name;
//
//    public bool DEBUG_deserialize;
//    public bool DEBUG_execute;
//    public bool DEBUG_save;
//    public bool DEBUG_load;
//
//
//    public string programsPath;
//
//    // Start is called once before the first execution of Update after the MonoBehaviour is created
//    void Awake() {
//        main = this;
//        programsPath = Application.persistentDataPath + "/Data/Programs/";
//        if (!Directory.Exists(programsPath)) {
//            Directory.CreateDirectory(programsPath);
//        }
//        var programsPaths = Directory.GetFiles(programsPath, "*.program");
//        for (int i = 0; i < programsPaths.Length; i++) {
//            programInfos.Add(new RobotProgramInfo() { name = Path.GetFileNameWithoutExtension(programsPaths[i]) });
//        }
//    }
//    object fileLock = new object();
//    public string LoadSerializedProgram(string name) {
//        lock (fileLock) {
//            return File.ReadAllText(programsPath + name + ".program");
//        }
//    }
//    public void SaveSerializedProgram(string name, string serializedProgram) {
//        lock (fileLock) {
//            if(programInfos.FirstOrDefault(val => val.name == name) == null) {
//                programInfos.Add(new RobotProgramInfo() { name = name });
//            }
//            File.WriteAllText(programsPath + name + ".program", serializedProgram);
//        }
//    }
//    public void DeleteProgram(string name) {
//        lock (fileLock) {
//            programInfos = programInfos.Where(val => val.name != name).ToList();
//            File.Delete(programsPath + name + ".program");
//        }
//    }
//
//    public RobotProgram LoadProgram(string name) {
//        return RobotProgram.Deserialize(LoadSerializedProgram(name));
//    }
//
//    // Update is called once per frame
//    void Update() {
//
//        if (DEBUG_load) {
//            DEBUG_load = false;
//            DEBUG_SerializedProgram = LoadSerializedProgram(DEBUG_name);
//            DEBUG_deserialize = true;
//        }
//        if (DEBUG_deserialize) {
//            DEBUG_deserialize = false;
//            program = RobotProgram.Deserialize(DEBUG_SerializedProgram);
//        }
//        if (DEBUG_execute) {
//            DEBUG_execute = false;
//            StartCoroutine(ProgramRoutine(program, configuration));
//        }
//    }
//    public IEnumerator ProgramRoutine(RobotProgram program, Transform configuration) {
//        yield return program.Execute(configuration);
//    }
//}
