using System.Collections;
using UnityEngine;
//[ExecuteInEditMode]
//public class TestProgramExecution : MonoBehaviour
//{
//
//
//    public string serializedProgram;
//    public RobotProgram program;
//    public Transform configuration;
//
//
//    public bool DEBUG_deserialize;
//    public bool DEBUG_execute;
//    // Start is called once before the first execution of Update after the MonoBehaviour is created
//    void Start()
//    {
//        
//    }
//
//    // Update is called once per frame
//    void Update()
//    {
//        if (DEBUG_deserialize) {
//            DEBUG_deserialize = false;
//            program = RobotProgram.Deserialize(serializedProgram);
//        }
//        if (DEBUG_execute) {
//            DEBUG_execute = false;
//
//            StartCoroutine(ProgramRoutine(program, configuration));
//        }
//    }
//    public IEnumerator ProgramRoutine(RobotProgram program, Transform configuration) {
//        yield return program.Execute(configuration);
//    }
//
//}
