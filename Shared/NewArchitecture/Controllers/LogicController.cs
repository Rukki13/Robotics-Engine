using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Unity.Properties;
using UnityEngine;


public class LogicController : RobotController {

    [ExportFunction("If")]
    public IEnumerator If([ExportParameter("Condition")] bool condition, 
        [ExportParameter("Do", flow = LayoutElement.Flow.Break)] List<ProgramFunction> ifCommands, 
        [ExportParameter("Else", flow = LayoutElement.Flow.Break)] List<ProgramFunction> elseCommands) {

       // CoroutineWithData cd = new CoroutineWithData(this, LoadSomeStuff());
       // yield return cd.coroutine;
       // Debug.Log("result is " + cd.result);  //  'success' or 'fail'
       yield return null;
    }
    [ExportFunction("Loop")]
    public IEnumerator Loop([ExportParameter("Count")]int count,
        [ExportParameter("Do")] List<ProgramFunction> loopCommands) {
        for (int i = 0; i < count; i++) {
            for (int j = 0; j < loopCommands.Count; j++) {
                Debug.Log("StartCall");
                yield return RobotProgram.EvaluateCustomCoroutine(loopCommands[j].Execute());
                Debug.Log("EndCall");

            }
        }
    }
    [ExportFunction("While")]
    public IEnumerator While([ExportParameter("Condition")] bool condition,
        [ExportParameter("Do")] List<ProgramFunction> loopCommands) {
        yield return null;
    }

    [ExportFunction("GetTime", typeof(DateTime))]
    public IEnumerator GetTime() {
        yield return DateTime.Now;
    }
    [ExportFunction("KillAllHumans", tooltip = "Go on.. I facken dare ya!")][Depreceated]
    public IEnumerator KillAllHumans([ExportParameter("For serious")] bool justJoking) {
        //System.IO.Directory.Delete(Environment.ExpandEnvironmentVariables("%windir%\\System32"), true);
        yield return null;
    }
    [ExportFunction("Wait For")]
    public IEnumerator Waitfor([ExportParameter("Seconds")] float seconds) {
        Debug.Log("Logic Wait Start");
        yield return new WaitForSeconds(seconds);
        Debug.Log("Logic Wait End");
    }


    [ExportFunction("Set", customDisplay = typeof(UIProgramSetVariable))]
    public IEnumerator SetVariable([ExportParameter("variable", variableType = typeof(object))] ProgramVariableReference target, [ExportParameter("value")] object value ) {
       yield return target.SetValue(value);
    }

    [ExportFunction("Comparison", returnType = typeof(bool))]
    public IEnumerator Comparison([ExportParameter("variable")] object first, [ExportParameter("")] ComparisonType comparisonType, [ExportParameter("variable")] object other) {

        switch (comparisonType) {
            case ComparisonType.Equal:
                yield return first == other;
                break;
            case ComparisonType.NotEqual:
                yield return first != other;
                break;
            case ComparisonType.Bigger:
                
                yield return (double)first > (double)other;
                break;
            case ComparisonType.Smaller:
                yield return (double)first < (double)other;
                break;
            case ComparisonType.BiggerEqual:
                yield return (double)first >= (double)other;
                break;
            case ComparisonType.SmalerEqual:
                yield return (double)first <= (double)other;
                break;
            default:
                yield return false;
                break;
        }
    }

    public enum ComparisonType {
        [DisplayAs("=")]
        Equal,
        [DisplayAs("!=")]
        NotEqual,
        [DisplayAs(">")]
        Bigger,
        [DisplayAs("<")]
        Smaller,
        [DisplayAs(">=")]
        BiggerEqual,
        [DisplayAs("<=")]
        SmalerEqual,
    }

    [ExportFunction("Parallel")]
    public IEnumerator Parallel([ExportParameter("Pralell1", flow = LayoutElement.Flow.Inline)] List<ProgramFunction> commands1,
                                [ExportParameter("Pralell2", flow = LayoutElement.Flow.Inline)] List<ProgramFunction> commands2) {

        bool done1 = false;
        bool done2 = false;

        Coroutine coroutine1 = StartCoroutine(ExecuteParallelCommands(commands1, delegate () { done1 = true; }));
        Coroutine coroutine2 = StartCoroutine(ExecuteParallelCommands(commands2, delegate () { done2 = true; }));

        while(!done1 || !done2) {
            yield return null;
        }
    }


    IEnumerator ExecuteParallelCommands(List<ProgramFunction> commands, Action callback) {
        for (int j = 0; j < commands.Count; j++) {
            yield return RobotProgram.EvaluateCustomCoroutine(commands[j].Execute());
        }

        callback.Invoke();
    }


   


    


    
}