using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class DashImage : MonoBehaviour
{
    public string fileName = "dashimage.png";
    public Image targetImage;

    void Start()
    {
        string fullPath = Path.Combine(Application.persistentDataPath, fileName);
        LoadImage(fullPath);
        targetImage.enabled = true;
    }

    public void Clicked()
    {
        gameObject.SetActive(false);
    }

    void LoadImage(string path)
    {
        if (!File.Exists(path))
        {
            Debug.LogWarning("Image file not found at: " + path);
            return;
        }

        byte[] imageData = File.ReadAllBytes(path);
        Texture2D tex = new Texture2D(2, 2);
        if (tex.LoadImage(imageData))
        {
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            targetImage.sprite = sprite;
        }
        else
        {
            Debug.LogError("Failed to load image data into Texture2D.");
        }
    }
}
