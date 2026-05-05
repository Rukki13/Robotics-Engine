using System;
using System.Collections.Generic;
using System.Threading;
using TruOS.Shared;
using UnityEngine;


public class LogicController : RobotController
{
    [ExportFunction("Group")]
    public void Group([ExportParameter("", flow = LayoutElement.Flow.Break)] List<ProgramFunction> groupCommands)
    {
        ProgramController context = ProgramController.GetContext(Thread.CurrentThread.ManagedThreadId);
        for (int j = 0; j < groupCommands.Count; j++)
        {
            groupCommands[j].ExecuteInstruction();
        }
    }

    [ExportFunction("If")]
    public void If([ExportParameter("Condition")] bool condition,
        [ExportParameter("Do", flow = LayoutElement.Flow.Break)] List<ProgramFunction> ifCommands,
        [ExportParameter("Else", flow = LayoutElement.Flow.Break)] List<ProgramFunction> elseCommands)
    {
        ProgramController context = ProgramController.GetContext(Thread.CurrentThread.ManagedThreadId);
        if (condition || !string.IsNullOrEmpty(context.programFunctionGuid))
        {
            for (int j = 0; j < ifCommands.Count; j++)
            {
                ifCommands[j].ExecuteInstruction();
            }
        }
        if (!condition || !string.IsNullOrEmpty(context.programFunctionGuid))
        {
            for (int j = 0; j < elseCommands.Count; j++)
            {
                elseCommands[j].ExecuteInstruction();
            }
        }
    }

    [ExportFunction("Loop")]
    public void Loop([ExportParameter("Count")] int count,
        [ExportParameter("Do")] List<ProgramFunction> loopCommands)
    {
        ProgramController context = ProgramController.GetContext(Thread.CurrentThread.ManagedThreadId);
        for (int i = 0; i < count; i++)
        {

            if (!string.IsNullOrEmpty(context.programFunctionGuid))
            {
                for (int j = 0; j < loopCommands.Count; j++)
                {
                    loopCommands[j].ExecuteInstruction();
                }
                if (!string.IsNullOrEmpty(context.programFunctionGuid))
                {
                    return;
                }
            }
            else
            {
                for (int j = 0; j < loopCommands.Count; j++)
                {
                    loopCommands[j].ExecuteInstruction();
                }
            }
        }
    }

    [ExportFunction("While")]
    public void While([ExportParameter("Not")] bool not, [ExportParameter("Condition")] ProgramVariableReference condition, [ExportParameter("Do")] List<ProgramFunction> loopCommands)
    {
        ProgramController context = ProgramController.GetContext(Thread.CurrentThread.ManagedThreadId);

        while (true)
        {
            if (!string.IsNullOrEmpty(context.programFunctionGuid))
            {
                for (int i = 0; i < loopCommands.Count; i++)
                {
                    loopCommands[i].ExecuteInstruction();
                }
                if (!string.IsNullOrEmpty(context.programFunctionGuid))
                {
                    return;
                }
            }
            else
            {
                object conditionValue = condition.GetValue();
                bool conditionTrue = false;
                if (conditionValue == null)
                {
                    conditionTrue = false;
                }
                else
                {
                    if (conditionValue.GetType() == typeof(bool))
                    {
                        conditionTrue = (bool)conditionValue;
                    }
                    else
                    {
                        try
                        {
                            long numberVal = (long)conditionValue;
                            conditionTrue = numberVal > 0;
                        }
                        catch { }
                    }
                }

                if (not)
                {
                    conditionTrue = !conditionTrue;
                }

                if (!conditionTrue)
                {
                    break;
                }
                for (int i = 0; i < loopCommands.Count; i++)
                {
                    loopCommands[i].ExecuteInstruction();
                }
            }
        }
    }

    [ExportFunction("GetTime", typeof(DateTime))]
    public DateTime GetTime()
    {
        return DateTime.Now;
    }

    [ExportFunction("Wait For")]
    public void Waitfor([ExportParameter("Seconds")] float seconds)
    {
        Debug.Log("Logic Wait Start");
        System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < seconds * 1000)
        {
            Thread.Sleep(1);
            if (ProgramController.WaitPause(() => sw.Stop()))
            {
                sw.Start();
            }
        }

        Debug.Log("Logic Wait End");
    }

    [ExportFunction("Set", customDisplay = typeof(UIProgramSetVariable))]
    public void SetVariable([ExportParameter("variable", variableType = typeof(object))] ProgramVariableReference target, [ExportParameter("value")] object value)
    {
        target.SetValue(value);
    }

    [ExportFunction("Increment")]
    public void Increment([ExportParameter("variable", variableType = typeof(int))] ProgramVariableReference target, [ExportParameter("value")] int value)
    {
        target.SetValue((int)target.GetValue() + value);
    }

    [ExportFunction("Comparison")]
    public bool Comparison([ExportParameter("variable")] object first, [ExportParameter("")] ComparisonType comparisonType, [ExportParameter("variable")] object other)
    {

        switch (comparisonType)
        {
            case ComparisonType.Equal:
                return first == other;
            case ComparisonType.NotEqual:
                return first != other;
            case ComparisonType.Bigger:
                return System.Convert.ToDouble(first) > System.Convert.ToDouble(other);
            case ComparisonType.Smaller:
                return (double)first < (double)other;
            case ComparisonType.BiggerEqual:
                return (double)first >= (double)other;
            case ComparisonType.SmalerEqual:
                return (double)first <= (double)other;
            default:
                return false;
        }
    }

    public enum ComparisonType
    {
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
    public void Parallel([ExportParameter("Paralell1", flow = LayoutElement.Flow.Inline)] List<ProgramFunction> commands1,
                         [ExportParameter("Paralell2", flow = LayoutElement.Flow.Inline)] List<ProgramFunction> commands2)
    {


        ProgramController context = ProgramController.GetContext(Thread.CurrentThread.ManagedThreadId);
        Stack<ProgramInstruction> callStack;
        lock (ProgramController.contextLock)
        {
            callStack = context.callStackLookup[Thread.CurrentThread.ManagedThreadId];
        }

        Exception e1 = null;
        Exception e2 = null;
        Thread t1 = new Thread(delegate ()
        {
            ProgramController.AddContext(Thread.CurrentThread.ManagedThreadId, context);
            lock (ProgramController.contextLock)
            {
                context.callStackLookup.Add(Thread.CurrentThread.ManagedThreadId, new Stack<ProgramInstruction>(callStack.ToArray()));
            }
            Debug.Log("Context add Thread " + Thread.CurrentThread.ManagedThreadId);
            try
            {
                for (int j = 0; j < commands1.Count; j++)
                {
                    commands1[j].ExecuteInstruction();
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                e1 = e;
            }
            finally
            {
                ProgramController.RemoveContext(Thread.CurrentThread.ManagedThreadId);
                lock (ProgramController.contextLock)
                {
                    context.callStackLookup.Remove(Thread.CurrentThread.ManagedThreadId);
                }
            }
        });
        Thread t2 = new Thread(delegate ()
        {

            ProgramController.AddContext(Thread.CurrentThread.ManagedThreadId, context);
            lock (ProgramController.contextLock)
            {
                context.callStackLookup.Add(Thread.CurrentThread.ManagedThreadId, new Stack<ProgramInstruction>(callStack.ToArray()));
            }
            try
            {
                for (int j = 0; j < commands2.Count; j++)
                {
                    commands2[j].ExecuteInstruction();
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                e2 = e;
            }
            finally
            {
                ProgramController.RemoveContext(Thread.CurrentThread.ManagedThreadId);
                lock (ProgramController.contextLock)
                {
                    context.callStackLookup.Remove(Thread.CurrentThread.ManagedThreadId);
                }
            }

        });

        lock (ProgramController.threadsLock)
        {
            context.activeThreads.Add(t1);
            context.activeThreads.Add(t2);
        }

        t1.Start();
        t2.Start();

        try
        {
            Exception exception = null;
            while (true)
            {
                if (!t1.IsAlive && !t2.IsAlive)
                {
                    break;
                }
                if (e1 != null)
                {
                    Debug.LogError("Thread1 has exception");
                    exception = e1;
                    break;
                }
                if (e2 != null)
                {
                    Debug.LogError("Thread2 has exception");
                    exception = e2;
                    break;
                }
                Thread.Sleep(1);
            }
            if (exception != null)
            {
                throw exception;
            }
        }
        finally
        {
            try { t1.Abort(); } catch { }
            try { t2.Abort(); } catch { }
            lock (ProgramController.threadsLock)
            {
                context.activeThreads.Remove(t1);
                context.activeThreads.Remove(t2);
            }
        }
    }
}