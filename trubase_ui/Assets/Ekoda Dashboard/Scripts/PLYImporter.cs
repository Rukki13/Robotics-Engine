using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

public class PLYImporter
{
    public static Mesh ImportPLY(string filePath)
    {
        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read);
        using var br = new BinaryReader(fs);

        // --- Parse Header ---
        int vertexCount = 0;
        int faceCount = 0;
        bool headerEnded = false;

        while (!headerEnded)
        {
            string line = ReadLine(br);
            if (line.StartsWith("element vertex"))
                vertexCount = int.Parse(line.Split(' ')[2]);
            else if (line.StartsWith("element face"))
                faceCount = int.Parse(line.Split(' ')[2]);
            else if (line.StartsWith("end_header"))
                headerEnded = true;
        }

        // --- Read Vertices ---
        Vector3[] vertices = new Vector3[vertexCount];
        Vector3[] normals = new Vector3[vertexCount];
        Color32[] colors = new Color32[vertexCount];

        for (int i = 0; i < vertexCount; i++)
        {
            double x = br.ReadDouble();
            double y = br.ReadDouble();
            double z = br.ReadDouble();

            // Validate numbers
            if (double.IsNaN(x) || double.IsNaN(y) || double.IsNaN(z) ||
                double.IsInfinity(x) || double.IsInfinity(y) || double.IsInfinity(z))
            {
                x = y = z = 0;
            }

            vertices[i] = new Vector3((float)x, (float)y, (float)z);

            double nx = br.ReadDouble();
            double ny = br.ReadDouble();
            double nz = br.ReadDouble();

            // Validate normals
            if (double.IsNaN(nx) || double.IsNaN(ny) || double.IsNaN(nz) ||
                double.IsInfinity(nx) || double.IsInfinity(ny) || double.IsInfinity(nz))
            {
                nx = ny = 0;
                nz = 1;
            }

            normals[i] = new Vector3((float)nx, (float)ny, (float)nz);

            byte cr = br.ReadByte();
            byte cg = br.ReadByte();
            byte cb = br.ReadByte();
            colors[i] = new Color32(cr, cg, cb, 255);
        }


        // --- Read Faces ---
        List<int> triangles = new List<int>();
        for (int i = 0; i < faceCount; i++)
        {
            byte vertexPerFace = br.ReadByte();
            int[] indices = new int[vertexPerFace];
            for (int j = 0; j < vertexPerFace; j++)
                indices[j] = br.ReadInt32();

            if (vertexPerFace == 3)
            {
                triangles.Add(indices[0]);
                triangles.Add(indices[1]);
                triangles.Add(indices[2]);
            }
            else if (vertexPerFace == 4)
            {
                // Convert quad to two triangles
                triangles.Add(indices[0]);
                triangles.Add(indices[1]);
                triangles.Add(indices[2]);

                triangles.Add(indices[0]);
                triangles.Add(indices[2]);
                triangles.Add(indices[3]);
            }
        }

        // --- Create Unity Mesh ---
        Mesh mesh = new Mesh
        {
            vertices = vertices,
            normals = normals,
            colors32 = colors,
            triangles = triangles.ToArray()
        };

        mesh.RecalculateBounds();

        Bounds b = mesh.bounds;
        if (float.IsNaN(b.min.x) || float.IsNaN(b.max.x))
        {
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
        }

        return mesh;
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
