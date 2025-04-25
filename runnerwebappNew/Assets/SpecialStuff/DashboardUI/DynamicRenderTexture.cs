using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public class DynamicRenderTexture : MonoBehaviour
{
    public Camera targetCamera;
    public RenderTexture renderTexture;

    private RawImage rimage;
    private int lastWidth;
    private int lastHeight;

    void Start()
    {
        rimage = GetComponent<RawImage>();
        UpdateRenderTexture();
    } 

    void Update()
    {
        if (Screen.width != lastWidth || Screen.height != lastHeight)
        {
            UpdateRenderTexture();
        }
    }

    void UpdateRenderTexture()
    {
        lastWidth = Screen.width;
        lastHeight = Screen.height;

        if (renderTexture != null)
        {
            renderTexture.Release();
        }

        renderTexture = new RenderTexture(lastWidth, lastHeight, 24);
        renderTexture.filterMode = FilterMode.Bilinear;
        targetCamera.targetTexture = renderTexture;
        rimage.texture = renderTexture;
    }
}
