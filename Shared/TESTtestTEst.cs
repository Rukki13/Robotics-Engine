using TruOS.Shared;
using UnityEngine;

public class TESTtestTEst : RobotDevice
{
    [Configurable]
    public int asdf;


    public override void Initialize()
    {
        base.Initialize();
    }


    [ExportFunction("draw")]
    public int Draw(bool isDONE, [ExportParameter("test", defaultValue = "testasdf")] string teasdf, [ExportParameter("testvar", variableType = typeof(string))]ProgramVariableReference asdf)
    {
        return 1;
    }



    public override void StopExecution()
    {
        base.StopExecution();
    }
    protected override void Update()
    {
        base.Update();
    }

    protected override void OnApplicationQuit()
    {
        base.OnApplicationQuit();
    }
}
