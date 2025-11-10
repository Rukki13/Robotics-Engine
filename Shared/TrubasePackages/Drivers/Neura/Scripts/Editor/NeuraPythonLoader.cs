using System.IO;
using UnityEditor;
using UnityEngine;

public class NeuraPythonLoader
{
#if UNITY_EDITOR
    [InitializeOnLoadMethod]
    private static void InitializeOnLoad()
    {
        string sourceDir = Path.Combine("Assets", "Shared", "Neura", "Python", "NeuraPy Scripts");
        string destinationDir = Path.Combine(Application.streamingAssetsPath, "Python", "NeuraPy Scripts");

        CopyDirectory(sourceDir, destinationDir, out bool copiedFile);
        if (copiedFile)
        {
            Debug.Log($"Copied files from {sourceDir} to {destinationDir}");
        }
    }

    private static void CopyDirectory(string sourceDir, string destinationDir, out bool copiedFile)
    {
        copiedFile = false;
        if (!Directory.Exists(destinationDir))
        {
            Directory.CreateDirectory(destinationDir);
        }

        string[] srcFiles = Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories);

        foreach (string file in srcFiles)
        {
            FileInfo srcInfo = new(file);

            // Do not copy .meta files, or Unity will get confused
            // Also do not copy .gitignore files, or git will get confused
            if (srcInfo.Extension != ".meta" && srcInfo.Name != ".gitignore")
            {
                string relativePath = file.Substring(sourceDir.Length + 1);
                string destinationPath = Path.Combine(destinationDir, relativePath);
                string destinationDirectory = Path.GetDirectoryName(destinationPath);

                if (!Directory.Exists(destinationDirectory))
                {
                    Directory.CreateDirectory(destinationDirectory);
                }

                if (File.Exists(destinationPath))
                {
                    FileInfo destInfo = new(destinationPath);

                    if (srcInfo.LastWriteTime > destInfo.LastWriteTime)
                    {
                        File.Copy(file, destinationPath, true);
                        copiedFile = true;
                    }
                }
                else
                {
                    File.Copy(file, destinationPath, true);
                    copiedFile = true;
                }
            }
        }
    }
#endif
}

