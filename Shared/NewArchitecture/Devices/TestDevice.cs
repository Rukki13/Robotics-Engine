using System.Collections;
using System.Collections.Generic;
using TruOS.Shared;
using UnityEngine;

public class TestDevice : RobotDevice
{
    public List<Vector2> blubb = new();

    [Realtime(Realtime.RealtimeLevel.Always)]
    public int testInt = 123;

    [Realtime(Realtime.RealtimeLevel.OnRequest)]    
    public List<Vector2> TestList
    {
        get
        {
            return blubb;
        }
        set
        {
            blubb = value;
        }
    }

    [ExportFunction("Banananana")]
    public void UrMom(int banana)
    {
        Debug.Log($"Banana :{banana}");
    }

    public override void Initialize()
    {
        base.Initialize();
        if (ownership == Ownership.Local)
        {
            StartCoroutine(MakeTestData());
        }
        else
        {
            StartCoroutine(PrintTestData());
        }
        Debug.Log($"TestDevice {ownership}!");
        operationState = OperationState.Ready;
    }

    protected override void Update()
    {
        base.Update();
    }

    private IEnumerator MakeTestData()
    {
        while (true)
        {
            TestList.Clear();

            for (int i = 0; i < 5; i++)
            {
                TestList.Add(Random.insideUnitCircle);
            }

            //Debug.Log($"Hello!");
            testInt++;
            yield return new WaitForSecondsRealtime(1.0f);
        }
        //while (true)
        //{
        //    testInt++;
        //    yield return new WaitForSecondsRealtime(0.001f);
        //}
    }

    private IEnumerator PrintTestData()
    {
        while (true)
        {
            Debug.Log($"{string.Join(" | ", TestList)} ({testInt})");
            yield return new WaitForSecondsRealtime(0.5f);
        }
        //while (true)
        //{
        //    Debug.Log(testInt);
        //    yield return new WaitForSecondsRealtime(0.001f);
        //}
    }
}
