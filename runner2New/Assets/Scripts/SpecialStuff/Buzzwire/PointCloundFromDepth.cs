using RosMessageTypes.Std;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TextCore.Text;
using UnityEngine.UI;
using static System.Net.Mime.MediaTypeNames;

public class PointCloundFromDepth : MonoBehaviour {
    public Texture _rawDepthTex { get { return rawDepthTex; } set { rawDepthTex = value as Texture2D; } }
    public Texture2D rawDepthTex;
    public Texture2D depthTex;
    public MeshFilter meshFilter;

    // Start is called before the first frame update
    void Start() {
        mesh = new Mesh();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.MarkDynamic();

        meshFilter.mesh = mesh;
        buffer = new RenderTexture(640/2, 480 / 2, 0);
        buffer.enableRandomWrite = true;
        buffer.Create();
        depthTex = new Texture2D(640 / 2, 480 / 2);

    }
    public Mesh mesh;
    public Intrins intrinsics;
    [Serializable]
    public class Intrins {
        public int width = 640;
        public int height = 480;
        public float ppx = 325.3683f;
        public float ppy = 232.7013f;
        public float fx = 390.8239f;
        public float fy = 390.8239f;
        public float[] coeffs = new float[] { 0, 0, 0, 0, 0 };
        //width:640, height:480, ppx:325.3683, ppy:232.7013, fx:390.8239, fy:390.8239, model:BrownConrady, coeffs:[0, 0, 0, 0, 0])
    }
    public RenderTexture buffer;
    public ComputeShader downsampleDepthFilter;
    public int mip = 2;
    // Update is called once per frame
    void Update() {


        if (rawDepthTex == null) {
            return;
        }
        
       // Graphics.Blit(streamTex, buffer);
        downsampleDepthFilter.SetTexture(0, "_Input", rawDepthTex);
        downsampleDepthFilter.SetTexture(0, "Result", buffer);
        downsampleDepthFilter.Dispatch(0, buffer.width / 8, buffer.width / 8, 1);
        RenderTexture.active = buffer;
        depthTex.ReadPixels(new Rect(0, 0, depthTex.width, depthTex.height), 0, 0);
        depthTex.Apply(true);
        Profiler.BeginSample("asdf");
        var pixels = depthTex.GetPixels();
        Vector3[] verts = new Vector3[pixels.Length];
        int i = 0;
        int w = depthTex.width;
        int h = depthTex.height;
        for (int _y = 0; _y < h; _y++) {
            for (int _x = 0; _x < w; _x++, i++) {
                float depth = 0.15f + pixels[i].r * (0.4f - 0.15f);
                if (depth < 0.155) { continue; }
        
                Vector3 point = new Vector3();
                float x = (_x * 2 - intrinsics.ppx) / intrinsics.fx;
                float y = (_y * 2 - intrinsics.ppy) / intrinsics.fy;
                float r2 = x * x + y * y;
                float f = 1;// + intrinsics.coeffs[0] * r2 + intrinsics.coeffs[1] * r2 * r2 + intrinsics.coeffs[4] * r2 * r2 * r2;
                float ux = x * f; //+ 2 * intrinsics.coeffs[2] * x * y + intrinsics.coeffs[3] * (r2 + 2 * x * x);
                float uy = y * f; //+ 2 * intrinsics.coeffs[3] * x * y + intrinsics.coeffs[2] * (r2 + 2 * y * y);
                x = ux;
                y = uy;
                point[0] = depth * x;
                point[1] = depth * y;
                point[2] = depth;
                verts[i] = point;
            }
        }
        Profiler.EndSample();

        Profiler.BeginSample("asdf2");

        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetIndices(Enumerable.Range(0, verts.Length).ToArray(), MeshTopology.Points, 0);
        Profiler.EndSample();
    }


}
