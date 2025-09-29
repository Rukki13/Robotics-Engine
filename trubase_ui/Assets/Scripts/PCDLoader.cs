using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;
using UnityEngine;

public class PCDLoader : MonoBehaviour
{
    public string filePath; // Relative to StreamingAssets or absolute path

    public Vector3[] LoadBinaryPCD(string path)
    {
        string[] lines;
        using (StreamReader sr = new StreamReader(path))
        {
            lines = sr.ReadToEnd().Split(new[] { "\n", "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
        }

        int headerEnd = 0;
        int pointCount = 0;
        int fields = 0;
        bool isBinary = false;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (line.StartsWith("FIELDS")) fields = line.Split(' ').Length - 1;
            if (line.StartsWith("POINTS")) pointCount = int.Parse(line.Split(' ')[1]);
            if (line.StartsWith("DATA"))
            {
                isBinary = line.Contains("binary");
                headerEnd = i + 1;
                break;
            }
        }

        if (!isBinary)
        {
            Debug.LogError("This loader only supports binary PCD files.");
            return null;
        }

        // Read binary data
        using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read))
        using (BinaryReader br = new BinaryReader(fs))
        {
            // Skip header
            fs.Seek(0, SeekOrigin.Begin);
            int skippedLines = 0;
            while (skippedLines < headerEnd)
            {
                ReadLine(br);
                skippedLines++;
            }

            Vector3[] points = new Vector3[pointCount];
            for (int i = 0; i < pointCount; i++)
            {
                float x = br.ReadSingle();
                float y = br.ReadSingle();
                float z = br.ReadSingle();

                points[i] = new Vector3(x, y, z);
                // Skip extra fields if exist
                for (int f = 3; f < fields; f++)
                    br.ReadSingle();
            }

            return points;
        }
    }
    private static string ReadLine(BinaryReader br)
    {
        List<byte> bytes = new List<byte>();
        byte b;
        while ((b = br.ReadByte()) != '\n')
        {
            if (b != '\r')
                bytes.Add(b);
        }
        return System.Text.Encoding.ASCII.GetString(bytes.ToArray());
    }
}
