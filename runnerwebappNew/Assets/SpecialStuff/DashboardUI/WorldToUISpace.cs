using UnityEngine;
using UnityEngine.UI;

public class WorldToUISpace : MonoBehaviour
{
    public Camera worldCamera;
    public Transform[] worldObjects;
    public RectTransform[] uiElements;
    public RectTransform uiCanvas;

    void Update()
    {
        for (int i = 0; i < worldObjects.Length; i++)
        {
            Vector3 screenPos = worldCamera.WorldToScreenPoint(worldObjects[i].position);
            if (screenPos.z > 0)
            {
                Vector2 uiPos;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(uiCanvas, screenPos, null, out uiPos);
                uiElements[i].anchoredPosition = uiPos;
            }
        }
    }
}
