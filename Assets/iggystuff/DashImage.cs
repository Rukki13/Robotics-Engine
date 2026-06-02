using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class DashImage : MonoBehaviour
{
    public string fileName = "dashimage.png";
    public Image targetImage;
    public Button secretButton;
    public string programPath;

    private int clickCounter = 0;
    private readonly System.Diagnostics.Stopwatch sw = new();

    private void Start()
    {
        targetImage.enabled = false;
        secretButton.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        //string fullPath = Path.Combine(Application.persistentDataPath, fileName);
        //LoadImage(fullPath);
        targetImage.enabled = true;

        LoadStartProgram();
    }

    public void ReenableDashScreen()
    {
        targetImage.enabled = true;
        secretButton.gameObject.SetActive(true);
        LoadStartProgram();
    }

    public void SecretButton()
    {
        clickCounter++;
        if (clickCounter == 3)
        {
            targetImage.enabled = false;
            secretButton.gameObject.SetActive(false);
            clickCounter = 0;
        }
    }
    public void Clicked()
    {
        StartCoroutine(PlayStartProgram());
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

    void LoadStartProgram()
    {
        if (PlayerPrefs.HasKey("StartProgram"))
        {
            Debug.Log("Start Program Name loaded successfully");
            programPath = PlayerPrefs.GetString("StartProgram");
        }
        else
        {
            Debug.LogError("No start program defined");
        }
    }


    IEnumerator PlayStartProgram()
    {
        yield return null;
        Debug.Log("Playing");

        if ((!sw.IsRunning || sw.ElapsedMilliseconds > 5000) && FindObjectOfType<ProgramController>().queue.Count == 0)
        {
            sw.Restart();
            FindObjectOfType<ProgramController>().AddProgramToQueueByName(programPath);
        }
        // yield return Cluster.main.LoadFile(programPath, delegate (bool success, string content)
        // {
        //     if (success)
        //     {
        //         ProgramEditor.main.LoadProgram(content);
        //         Debug.Log("Loaded Start Program");
        //         ProgramEditor.main.OnClickPlay();
        //         Debug.Log("Played Start Program");
        //     } else
        //         Debug.LogError("Loading Start Program failed");
        // });
    }
}
