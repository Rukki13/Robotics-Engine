using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class NeuraPythonApiCaller
{
    private StartPythonProcess _python;
    private System.Diagnostics.Process tcpProcess = null;
    private System.Diagnostics.Process jointProcess = null;

    public NeuraPythonApiCaller()
    {
        _python = new(string.Empty);
    }

    public void StopNeuraPythonApiCaller()
    {
        EndProcesses();
    }

    public Task RunProgramAsync(string programName)
    {
        bool finished = false;
        _python.StartScript(Path.Combine(Application.streamingAssetsPath, "Python", "NeuraPy Scripts", "runProgram.py"),
            new string[] { $"\"{programName}\"" }, null,
            delegate (List<string> _)
            {
                finished = true;
            });

        return Task.Run(delegate ()
        {
            while (!finished)
            {
                Thread.Sleep(TimeSpan.FromMilliseconds(10));
            }
        });
    }

    // TODO: This has nothing to do with Neura functioning. Delete after EKODA.
    public Task CallSpecialScript()
    {
        bool finished = false;
        _python.StartScript(Path.Combine(Application.streamingAssetsPath, "Python", "NeuraPy Scripts", "EKODA", "ekoda_process_cloud_v3.py"),
            null, null,
            delegate (List<string> _)
            {
                finished = true;
            });

        return Task.Run(delegate ()
        {
            while (!finished)
            {
                Thread.Sleep(TimeSpan.FromMilliseconds(10));
            }
        });
    }

    public Task ListPrograms(Action<List<string>> outputCb)
    {
        return Task.Run(() =>
        {
            List<string> scriptResult = new();
            bool finished = false;
            _python.StartScript(Path.Combine(Application.streamingAssetsPath, "Python", "NeuraPy Scripts", "listPrograms.py"),
                null, null,
                delegate (List<string> r)
                {
                    scriptResult = r;
                    finished = true;
                }
            );

            while (!finished)
            {
                Thread.Sleep(50);
            }

            string[] parsed = Array.Empty<string>();
            foreach (string s in scriptResult)
            {
                if (s.Contains("PROGS"))
                {
                    parsed = s.Split(';');
                }
            }

            List<string> r = new();
            for (int i = 1; i < parsed.Length; i++)
            {
                r.Add(parsed[i]);
            }
            outputCb.Invoke(r);
        });
    }

    public IEnumerator GetMotionStatus(Action<string> outputCb)
    {
        List<string> scriptResult = new();
        bool finished = false;
        _python.StartScript(Path.Combine(Application.streamingAssetsPath, "Python", "NeuraPy Scripts", "getMotionStatus.py"),
            null, null,
            delegate (List<string> r)
            {
                scriptResult = r;
                finished = true;
            }
        );

        yield return new WaitUntil(delegate () { return finished; });

        string[] parsed = Array.Empty<string>();
        foreach (string s in scriptResult)
        {
            if (s.Contains("MOTIONSTATUS"))
            {
                parsed = s.Split(';');
                outputCb.Invoke(parsed[1]);
            }
        }
    }

    public IEnumerator StartGetTcpPosition(Action<List<float>> outputCb)
    {
        bool finished = false;
        tcpProcess?.Kill();
        _python.StartContiuousScript(Path.Combine(Application.streamingAssetsPath, "Python", "NeuraPy Scripts", "getPose.py"),
            null, null,
            delegate (System.Diagnostics.Process p)
            {
                tcpProcess = p;
                finished = true;
            },
            delegate (string line)
            {
                List<float> result = new();
                string[] lineSplit = line.Trim(new char[] { '[', ']' }).Split(',');

                foreach (string numberStr in lineSplit)
                {
                    bool succ = float.TryParse(numberStr, out float value);
                    if (succ)
                    {
                        result.Add(value);
                    }
                    else
                    {
                        Debug.LogError($"Could not parse {numberStr} to float");
                    }
                }

                outputCb?.Invoke(result);
            }
        );

        yield return new WaitUntil(delegate () { return finished; });
    }

    public IEnumerator StartGetJoints(Action<List<float>> outputCb)
    {
        bool finished = false;
        jointProcess?.Kill();
        _python.StartContiuousScript(Path.Combine(Application.streamingAssetsPath, "Python", "NeuraPy Scripts", "getJoints.py"),
            null, null,
            delegate (System.Diagnostics.Process p)
            {
                jointProcess = p;
                finished = true;
            },
            delegate (string line)
            {
                List<float> result = new();
                string[] lineSplit = line.Trim(new char[] { '[', ']' }).Split(',');

                foreach (string numberStr in lineSplit)
                {
                    bool succ = float.TryParse(numberStr, out float value);
                    if (succ)
                    {
                        result.Add(value);
                    }
                    else
                    {
                        //Debug.LogError($"Could not parse {numberStr} to float");
                    }
                }

                outputCb?.Invoke(result);
            }
        );

        yield return new WaitUntil(delegate () { return finished; });
    }

    public void EndProcesses()
    {
        if (tcpProcess != null)
        {
            tcpProcess.StandardInput.Write('e');
            tcpProcess.StandardInput.Write('\r');
            tcpProcess.StandardInput.Write('\n');
            tcpProcess.StandardInput.Flush();

            if (!tcpProcess.WaitForExit(1500))
            {
                Debug.LogError($"Neura TCP process has not exited.");
                tcpProcess.Kill();
            }
        }

        if (jointProcess != null)
        {
            jointProcess.StandardInput.Write('e');
            jointProcess.StandardInput.Write('\r');
            jointProcess.StandardInput.Write('\n');
            jointProcess.StandardInput.Flush();

            if (!jointProcess.WaitForExit(1500))
            {
                Debug.LogError($"Neura Joint process has not exited.");
                jointProcess.Kill();
            }
        }
    }
}
