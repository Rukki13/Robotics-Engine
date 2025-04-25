using System.Collections.Generic;
using System;
using UnityEngine;
using System.IO;
using System.Linq;
using System.IO.Compression;

public class BackupManager : MonoBehaviour
{
    public static BackupManager main;

    string backupPath;
    string dataPath;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        main = this;
        backupPath = Application.persistentDataPath + "/Backups/";
        dataPath = Application.persistentDataPath + "/Data/";
        if (!Directory.Exists(backupPath)) {
            Directory.CreateDirectory(backupPath);
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public List<string> GetBackupsList() {
        try {
            return Directory.GetFiles(backupPath).Select(val => Path.GetFileNameWithoutExtension(val)).ToList();
        } catch (Exception e) {
            Debug.LogException(e);
            return new List<string>();
        }
    }



    public bool CreateBackup(string backupname) {
        try {
             var tempPath = backupPath + backupname + ".zip";
            if (!File.Exists(tempPath)) {
                ZipFile.CreateFromDirectory(dataPath, tempPath, System.IO.Compression.CompressionLevel.Fastest, false);
                return true;
            }
        } catch (Exception e) {
            Debug.LogException(e);
        }
        return false;
    }

    public bool RestoreBackup(string backupname) {
        try {
            var path = backupPath + backupname + ".zip";
            if (File.Exists(path)) {
                DirectoryInfo directory = new DirectoryInfo(dataPath);
                directory.Delete(true);
                Directory.CreateDirectory(dataPath);
                ZipFile.ExtractToDirectory(path, dataPath);
                return true;
            }

        } catch (Exception e) {
            Debug.LogException(e);
        }
        return false;

    }
}
