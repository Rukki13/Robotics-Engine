using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;


[Serializable]
public class FileInformations
{
    public string directory;
    public FileInformation[] files;

    public FileInformations()
    {
    }

    public FileInformations(string directory, FileInformation[] files)
    {
        this.directory = directory;
        this.files = files;
    }
}
[Serializable]
public class FileInformation
{
    public string name;
    public string extension;
    public bool isDirectory;

    public FileInformation()
    {

    }
    public FileInformation(string path)
    {
        name = Path.GetFileNameWithoutExtension(path);
        extension = Path.GetExtension(path).Replace(".", "");
        isDirectory = Directory.Exists(path);
    }
}
public class FileManager : MonoBehaviour
{
    private static FileManager _main;
    public static FileManager main
    {
        get
        {
            if (_main == null)
            {
                _main = FindObjectOfType<FileManager>();
            }

            return _main;
        }
    }

    public string dataPath;

    public string AbsolutePath(string localPath)
    {
        if (localPath == null)
        {
            return dataPath;
        }
        else
        {
            return dataPath + localPath.Replace("..", "");//prevent access to whole filesystem
        }
    }

    public IEnumerator Initialize()
    {
        dataPath = Application.persistentDataPath + "/Data/Files/";
        if (!Directory.Exists(dataPath))
        {
            Directory.CreateDirectory(dataPath);
        }
        yield return null;
    }

    public FileInformations ListFiles(string path, string[] extensions = null)
    {
        if (!Directory.Exists(AbsolutePath(path)))
        {
            Directory.CreateDirectory(AbsolutePath(path));
            Debug.Log($"Created directory: {AbsolutePath(path)}");
        }

        var files = Directory.GetFiles(AbsolutePath(path)).Select(val => val.Replace("\\", "/")).ToArray();
        if (extensions != null)
        {
            var s = extensions.Select(val => val.ToLower()).ToList();
            files = files.Where(val => s.Contains(Path.GetExtension(val).Replace(".", "").ToLower())).ToArray();
        }
        var infos = files.Select(val => new FileInformation(val)).ToArray();
        return new FileInformations(path, infos);
    }
    public string LoadFile(string path)
    {
        return File.ReadAllText(AbsolutePath(path));
    }
    public void SaveFile(string path, string content)
    {

        var absolutePath = AbsolutePath(path);
        var dirName = Path.GetDirectoryName(absolutePath);
        if (!Directory.Exists(dirName))
        {
            Directory.CreateDirectory(dirName);
        }
        File.WriteAllText(absolutePath, content);
        for (int i = 0; i < watchers.Count; i++)
        {
            watchers[i].changes = true;
        }
    }
    public bool DeleteFile(string path)
    {
        if (File.Exists(AbsolutePath(path)))
        {
            File.Delete(AbsolutePath(path));
            return true;
        }
        else
        {
            return false;
        } 
    }

    List<FolderWatch> watchers = new List<FolderWatch>();
    public FolderWatch AddWatch(string path)
    {

        var watch = new FolderWatch() { path = path };
        watchers.Add(watch);
        return watch;
    }
    public void RemoveWatch(FolderWatch watch)
    {
        watchers.Remove(watch);
    }
    public class FolderWatch
    {
        public string path;
        public bool changes;
    }



}
