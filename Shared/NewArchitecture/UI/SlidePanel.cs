using UnityEngine;
using System.Collections;

public class SlidePanel : MonoBehaviour {
    public RectTransform panel;
    public float resizeDuration = 0.2f;
    public bool isFullscreen = true;
    Vector2 fullSize;
    Vector2 halfSize;
    Vector2 fullPos;
    Vector2 halfPos;

    void Start() {
        fullSize = panel.sizeDelta;
        fullPos = panel.anchoredPosition;
        halfSize = new Vector2(fullSize.x / 2f, fullSize.y);
        halfPos = new Vector2(fullPos.x + fullSize.x / 4f, fullPos.y);
    }

    public void TogglePanel() {
        StopAllCoroutines();
        Vector2 targetSize = isFullscreen ? halfSize : fullSize;
        Vector2 targetPos = isFullscreen ? halfPos : fullPos;
        StartCoroutine(ResizeTo(targetSize, targetPos));
        isFullscreen = !isFullscreen;
    }

    IEnumerator ResizeTo(Vector2 targetSize, Vector2 targetPos) {
        Vector2 startSize = panel.sizeDelta;
        Vector2 startPos = panel.anchoredPosition;
        float time = 0;
        while (time < resizeDuration) {
            time += Time.deltaTime;
            float t = time / resizeDuration;
            panel.sizeDelta = Vector2.Lerp(startSize, targetSize, t);
            panel.anchoredPosition = Vector2.Lerp(startPos, targetPos, t);
            yield return null;
        }
        panel.sizeDelta = targetSize;
        panel.anchoredPosition = targetPos;
    }
}
