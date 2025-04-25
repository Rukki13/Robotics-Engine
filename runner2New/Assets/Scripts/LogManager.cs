using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using System;

public class LogManager : MonoBehaviour
{
    public static LogManager main = null;
    public bool showDebugMessage;
    private int logID = 0;

    void Awake()
    {
        if (main == null)
        {
            main = this;
        }
    }

    public void PublicLogManager(string t_logtxt, int t_logType)
    {
        if (t_logType == 3 && !showDebugMessage)
            return;

        string t_ct = DateTime.Now.ToString("HH:mm:ss");
        string t_log = "";
        switch (t_logType)
        {
            case 0:
                {
                    t_log = string.Format("[{0}] [Info]: {1}", t_ct, t_logtxt);
                    break;
                }
            case 1:
                {
                    t_log = string.Format("[{0}] [Warning]: {1}", t_ct, t_logtxt);
                    break;
                }
            case 2:
                {
                    t_log = string.Format("[{0}] [Error]: {1}", t_ct, t_logtxt);
                    //if (!StartTruOS.main.IsServerMode)
                    //{
                    //    UIManager.main.ShowErrorMessage(t_logtxt);
                    //}
                    break;
                }
            case 3:
                {
                    t_log = string.Format("[{0}] [Debug]: {1}", t_ct, t_logtxt);
                    break;
                }
        }

        Debug.Log(t_log);
        StartTruOS.main.truOSInformation.AddNewMessage("", t_logtxt, (TruOSTypeMessage)t_logType);
    }
}
