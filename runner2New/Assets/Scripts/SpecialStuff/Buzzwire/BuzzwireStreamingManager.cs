using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class BuzzwireStreamingManager : MonoBehaviour
{

   // public Realsense realsense;
    public SimpleMediaStreamSender streamSender;
    //public RawImage test;
    void Start() {

        StartCoroutine(Startup());


    }
    //public Material depthMaterial;
    //public RenderTexture depthTex;
    // Update is called once per frame
    void Update() {
        ////if(_depthCamera != null) {
        ////    Graphics.Blit(tcpCamera, overlayTex, overlayMaterial, 0);
        ////}
        //if (depthCamera != null) {
        //    Graphics.Blit(depthCamera, depthTex, depthMaterial, 0);
        //}
        ////RenderTexture.active = overlayTex;
        ////readbackTex.ReadPixels(new Rect(0, 0, readbackTex.width, readbackTex.height), 0, 0);
        ////readbackTex.Apply();
       // if (realsense.depth != null && depthTex != null) {
       //     Graphics.Blit(realsense.depth, depthTex, depthMaterial, 0);
       // }

    }
    public WebCamTexture wideAngleCamera;
    IEnumerator Startup() {
        yield return null;
        Debug.Log(string.Join(":>\n", WebCamTexture.devices.Select(val => val.name)));

        try {
            wideAngleCamera = new WebCamTexture(WebCamTexture.devices.Select(val => val.name).First(), 320, 240);
            wideAngleCamera.Play();
            if (wideAngleCamera.width != 16) {
                streamSender.textures.Add(wideAngleCamera);
            }
        } catch (Exception e) {
            Debug.LogException(e);
        }

        //try {
        //    tcpCamera = new WebCamTexture("Intel(R) RealSense(TM) Depth Camera 435i RGB");
        //    tcpCamera.Play();
        //    if(tcpCamera.width != 16) {
        //        overlayTex = new RenderTexture(tcpCamera.width, tcpCamera.height, 0, UnityEngine.Experimental.Rendering.GraphicsFormat.B8G8R8A8_SRGB);
        //        overlayTex.Create();
        //        sender.textures.Add(overlayTex);
        //        previewTextures[1].texture = tcpCamera;
        //        readbackTex = new Texture2D(tcpCamera.width, tcpCamera.height);
        //    }
        //
        //} catch (Exception e) {
        //    Debug.LogException(e);
        //}
        //while (realsense.color == null) {
        //    yield return new WaitForEndOfFrame();
        //}
        //test.texture = realsense.color;
        //streamSender.textures.Add(realsense.color);
        //previewTextures[1].texture = tcpCamera;

        //while (depthCamera == null) {
        //    yield return new WaitForEndOfFrame();
        //}
        //
        //depthTex = new RenderTexture(realsense.depth.width, realsense.depth.height, 0, UnityEngine.Experimental.Rendering.GraphicsFormat.B8G8R8A8_UNorm);
        //depthTex.Create();
        //streamSender.textures.Add(depthTex);
        //readbackTex = new Texture2D(depthTex.width, depthTex.height);
        //depthMaterial.mainTexture = realsense.depth;
        yield return new WaitForSecondsRealtime(2);


        streamSender.StartServer();


        Debug.Log("camera initialized");
        //overlayMaterial.SetTexture("_BaseColor", tcpCamera);
        //overlayMaterial.SetTexture("_OverlayDepth", depthCamera);


    }
}
