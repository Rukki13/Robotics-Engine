using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Reflection;
using System.Linq;
using System.Text;
using System.IO;

public class LogParameter : Attribute {

}
public class Log : MonoBehaviour
{

    HashSet<ILogable> loggers = new HashSet<ILogable>();


    // Update is called once per frame
    void Update()
    {
        var _loggers = FindObjectsOfType<ILogable>();

        foreach (var logger in _loggers) {
            if(!loggers.Contains(logger)) {
                if (logger.gameObject.activeSelf && logger.enabled) {
                    loggers.Add(logger);
                    Debug.Log("added logger " + logger.gameObject.name);
                }
            }
        }

        for (int i = 0; i < loggers.Count; i++) {
            var logger = loggers.ElementAt(i);
            logger.OnLog();
            if(!logger.gameObject.activeSelf || !logger.enabled) {
                loggers.Remove(logger);
                Debug.Log("removed logger " + logger.gameObject.name);

            }
        }
    }










}


public abstract class ILogable : MonoBehaviour {
    public int logInterval = 60;
    FieldInfo[] fields;
    PropertyInfo[] properties;

    string logPath;
    //string eventLogPath;
    static string timeString = DateTime.Now.ToString("yyyy_MM_dd__HH_mm_ss");
    public void CreateFiles() {

        

        //logPath = Application.persistentDataPath + "/Logs/" + gameObject.name + "/Log" + timeString + ".csv";
        string logDir = Application.persistentDataPath + "/Logs";
        if (!Directory.Exists(logDir)) {
            Debug.Log("Create Directory " + logDir);
            Directory.CreateDirectory(logDir);
        }
         logDir += "/" + timeString;
        if (!Directory.Exists(logDir)) {
            Debug.Log("Create Directory " + logDir);
            Directory.CreateDirectory(logDir);
        }
        logPath = logDir + "/" + gameObject.name + ".csv";
        Debug.Log("LogFile is setup in " + logPath);

      
        //eventLogPath = Application.persistentDataPath + "/Logs/" + gameObject.name + "/Events" + timeString + ".csv";
        fields = this.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Where(val => val.GetCustomAttribute(typeof(LogParameter)) != null).ToArray();
        properties = this.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Where(val => val.GetCustomAttribute(typeof(LogParameter)) != null).ToArray();
        StringBuilder sb = new StringBuilder();
        sb.Append("time, event ");
        for (int i = 0; i < fields.Length; i++) {
            sb.Append(",");
            sb.Append(fields[i].Name);
        }
        for (int i = 0; i < properties.Length; i++) {
            sb.Append(",");
            sb.Append(properties[i].Name);
        }
       
        File.WriteAllText(logPath, sb.ToString());
       
    }


    System.Diagnostics.Stopwatch logSW = new System.Diagnostics.Stopwatch();
    public void OnLog() {

        if (logInterval > 0 && (!logSW.IsRunning || logSW.ElapsedMilliseconds > logInterval * 1000)) {
            lock (this) {

                if (string.IsNullOrWhiteSpace(logPath)) {
                    CreateFiles();
                }

                logSW.Restart();
                StringBuilder sb = new StringBuilder();
                sb.Append('\n');
                sb.Append(DateTime.Now.ToString());
                sb.Append(",");
                for (int i = 0; fields != null && i <  fields.Length; i++) {
                    sb.Append(",");


                    var fv = fields[i].GetValue(this);
                    string sv = fv.ToString();
                    
                    if (fields[i].FieldType.IsArray) {
                        List<string> svs = new List<string>();
                        var arr = (Array)fv;
                        for (int j = 0; j < arr.Length; j++) {
                            svs.Add(arr.GetValue(j).ToString());
                        }
                        sv = string.Join(",", svs);
                    }
                    if (sv.Contains(',')) {
                        sb.Append("\"" + sv.Replace("\"", "\"\"") + "\"");
                    } else {
                        sb.Append(sv);
                    }
                }
                for (int i = 0; properties != null && i < properties.Length; i++) {
                    sb.Append(",");
                    var fv = properties[i].GetValue(this);
                    string sv = fv.ToString();
                    if (properties[i].PropertyType.IsArray) {
                        List<string> svs = new List<string>();  
                        var arr = (Array)fv;
                        for (int j = 0; j < arr.Length; j++) {
                            svs.Add(arr.GetValue(j).ToString());
                        }
                        sv = string.Join(",", svs);
                    }


                    if (sv.Contains(',')) {
                        sb.Append("\"" + sv.Replace("\"", "\"\"") + "\"");
                    } else {
                        sb.Append(sv);
                    }
                }
                
                File.AppendAllText(logPath, sb.ToString());
            }
        }
    }

    public void LogEvent(string log) {
        lock (this) {
            if (logPath == null) {
                CreateFiles();
            }
            Debug.Log(log);
            File.AppendAllText(logPath, "\n" + DateTime.Now + ", " + "\""+ log.Replace("\"", "\"\"") + "\"");
        }
    }


}