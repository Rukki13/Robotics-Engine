using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class StreamingManager : MonoBehaviour
{
    public SimpleMediaStreamSender sender;
    public WebCamTexture wideAngleCamera;
    public Texture tcpCamera;
    public Texture depthCamera;

    public List<UnityEngine.UI.RawImage> previewTextures;
    public Texture _depthCamera { get { return depthCamera; } set { depthCamera = value; } }
    public Texture _colorCamera { get { return tcpCamera; } set { tcpCamera = value; } }

    public Material overlayMaterial;
    public Material depthMaterial;

    public RenderTexture overlayTex;
    public RenderTexture depthTex;

    public Texture2D readbackTex;


    public Slider zSliderMin;
    // Start is called before the first frame update
    void Start()
    {
        StartCoroutine(Startup());


    }

    // Update is called once per frame
    void Update()
    {
        //if(_depthCamera != null) {
        //    Graphics.Blit(tcpCamera, overlayTex, overlayMaterial, 0);
        //}
        if (depthCamera != null) {
            Graphics.Blit(depthCamera, depthTex, depthMaterial, 0);
        }
        //RenderTexture.active = overlayTex;
        //readbackTex.ReadPixels(new Rect(0, 0, readbackTex.width, readbackTex.height), 0, 0);
        //readbackTex.Apply();


    }

    IEnumerator Startup() {
        Debug.Log(string.Join(":>\n", WebCamTexture.devices.Select(val => val.name)));
        try {
            wideAngleCamera = new WebCamTexture("HD Webcam", 320,240);
            wideAngleCamera.Play();
            if (wideAngleCamera.width != 16) {
                sender.textures.Add(wideAngleCamera);
                previewTextures[0].texture = wideAngleCamera;
            }
        } catch(Exception e) {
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
        while (tcpCamera == null) {
            yield return new WaitForEndOfFrame();
        }
        sender.textures.Add(tcpCamera);
        previewTextures[1].texture = tcpCamera;

        while (depthCamera == null) {
            yield return new WaitForEndOfFrame();
        }

        depthTex = new RenderTexture(depthCamera.width, depthCamera.height, 0, UnityEngine.Experimental.Rendering.GraphicsFormat.B8G8R8A8_UNorm);
        depthTex.Create();
        sender.textures.Add(depthTex);
        previewTextures[2].texture = depthTex;
        readbackTex = new Texture2D(depthTex.width, depthTex.height);
        depthMaterial.mainTexture = depthCamera;



        sender.StartServer();



        overlayMaterial.SetTexture("_BaseColor", tcpCamera);
        overlayMaterial.SetTexture("_OverlayDepth", depthCamera);

        Debug.Log("asdf");
        
    }
}
