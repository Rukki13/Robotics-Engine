using UnityEngine;

public class SlidePanel : MonoBehaviour {
    public RectTransform panel;
    public float slideDuration = 0.2f;
    public bool isVisible = false;
    public Vector2 onScreenPos = Vector2.zero;
    public Vector2 offScreenPos;
    public Vector2 direction = new Vector2(0, -1);

    void Start() {
        //offScreenPos = new Vector2(-Screen.width, 0);
        //panel.anchoredPosition = offScreenPos;
    }

    public void TogglePanel() {
        StopAllCoroutines();
        if (isVisible) {
            StartCoroutine(SlideTo(offScreenPos + new Vector2(direction.x * Screen.width, direction.y * Screen.height)));

        } else {

            StartCoroutine(SlideTo(onScreenPos ));
        }

        isVisible = !isVisible;
    }

    System.Collections.IEnumerator SlideTo(Vector2 targetPos) {
        Vector2 startPos = panel.anchoredPosition;
        float time = 0;
        while (time < slideDuration) {
            time += Time.deltaTime;
            panel.anchoredPosition = Vector2.Lerp(startPos, targetPos, time / slideDuration);
            yield return null;
        }
        panel.anchoredPosition = targetPos;
    }
}
