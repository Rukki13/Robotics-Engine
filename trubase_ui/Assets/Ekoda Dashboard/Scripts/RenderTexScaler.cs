using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
[ExecuteAlways]
public class RenderTexScaler : MonoBehaviour
{
    public Camera renderCamera;

    private RawImage rawImage;
    private RenderTexture currentRenderTexture;

    private int lastWidth;
    private int lastHeight;

    void Awake()
    {
        rawImage = GetComponent<RawImage>();
        UpdateRenderTexture();
    }

    void Update()
    {
        RectTransform rt = rawImage.rectTransform;
        int width = Mathf.RoundToInt(rt.rect.width);
        int height = Mathf.RoundToInt(rt.rect.height);

        if (width != lastWidth || height != lastHeight)
        {
            UpdateRenderTexture();
        }
    }

    void UpdateRenderTexture()
    {
        RectTransform rt = rawImage.rectTransform;

        int width = Mathf.Max(1, Mathf.RoundToInt(rt.rect.width));
        int height = Mathf.Max(1, Mathf.RoundToInt(rt.rect.height));

        lastWidth = width;
        lastHeight = height;

        if (currentRenderTexture != null)
        {
            currentRenderTexture.Release();
            DestroySafe();
        }

        currentRenderTexture = new RenderTexture(width, height, 24);
        currentRenderTexture.name = "DynamicRenderTexture";

        rawImage.texture = currentRenderTexture;

        if (renderCamera != null)
        {
            renderCamera.targetTexture = currentRenderTexture;
        }
    }

    void OnDestroy()
    {
        if (currentRenderTexture != null)
        {
            currentRenderTexture.Release();

            DestroySafe();
        }
    }

    private void DestroySafe()
    {
        if (renderCamera.targetTexture != currentRenderTexture) return;
        if (Application.isPlaying)
        {
            Destroy(currentRenderTexture);
        }
        else
        {
            DestroyImmediate(currentRenderTexture);
        }
    }
}
