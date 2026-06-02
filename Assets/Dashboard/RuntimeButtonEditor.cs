using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using System.IO;
using TMPro;
using UnityEditor;
using SFB;
using System.Linq;
public class RuntimeButtonEditor : MonoBehaviour
{
    public bool editMode;
    [Header("UI References")]
    public GameObject infoPanel;
    public TMP_InputField nameInput;
    public TMP_InputField widthInput;
    public TMP_InputField heightInput;
    public TMP_InputField xInput;
    public TMP_InputField yInput;
    public TMP_InputField colorInput;
    public TMP_InputField picturePath;
    public Button browsePicture;
    public Image colorpreview;
    public TMP_Dropdown programDropdown;
    public Toggle editToggle;
    public Button newButton;
    public Button updateButton;
    public Button deleteButton;
    public Button undoButton;

    [Header("Prefabs & Containers")]
    public GameObject buttonPrefab;
    public RectTransform canvasTransform;

    private Dictionary<string, GameObject> buttons = new Dictionary<string, GameObject>();

    private List<ButtonData> buttonDataList = new List<ButtonData>();
    private string savePath;
    public string currentButtonId;

    public static RuntimeButtonEditor main;
    void Awake()
    {
        main = this;
        savePath = Path.Combine(Application.persistentDataPath, "buttons.json");
        LoadButtons();

        newButton.onClick.AddListener(() => OpenButtonPanel());
        updateButton.onClick.AddListener(CreateOrUpdateButton);
        deleteButton.onClick.AddListener(DeleteButton);
        undoButton.onClick.AddListener(UndoDrag);
        colorInput.onEndEdit.AddListener((s) => UpdatePreviewImage());
        editToggle.onValueChanged.AddListener((on)=> EnableEdit(on));
        browsePicture.onClick.AddListener(BrowsePicture);
    }

    void EnableEdit(bool on)
    {
        editMode = on;
        newButton.gameObject.SetActive(on);
    }

    public void OpenButtonPanel(ButtonData data = null)
    {
        programDropdown.options = (EnvironmentManager.main.activeEnvironment.GetComponentInChildren<ProgramController>() as IProgramControll).AvailablePrograms().Select(val => new TMP_Dropdown.OptionData(val)).ToList();
        infoPanel.SetActive(true); 
        if(data!= null)
        {
            currentButtonId = data.id;
            ShowCurrentButtonData(data);
        }
    }

    public void ShowCurrentButtonData(ButtonData data)
    {
        nameInput.text = data.name;
        widthInput.text = data.size.x.ToString("F2");
        heightInput.text = data.size.y.ToString("F2");
        xInput.text = data.position.x.ToString("F2");
        yInput.text = data.position.y.ToString("F2");
        colorInput.text = "#" + ColorUtility.ToHtmlStringRGB(data.color);
        colorpreview.color = data.color;
        programDropdown.value = programDropdown.options.FindIndex(o => o.text == data.functionData);
        picturePath.text = data.picturepath;
    }

    void UpdatePreviewImage()
    {
        Color color;
        ColorUtility.TryParseHtmlString(colorInput.text, out color);
        colorpreview.color = color;
    }

    void CreateOrUpdateButton()
    {
        string name = nameInput.text;
        if (string.IsNullOrEmpty(name)) return;

        Vector2 size = new Vector2(float.Parse(widthInput.text), float.Parse(heightInput.text));
        Vector2 pos = new Vector2(float.Parse(xInput.text), float.Parse(yInput.text));
        string programName = programDropdown.options[programDropdown.value].text;
        string picPath = picturePath.text;
        Color color;
        ColorUtility.TryParseHtmlString(colorInput.text, out color);

        GameObject buttonObj;
        string id;
        if (!string.IsNullOrEmpty(currentButtonId))
        {
            buttonObj = buttons[currentButtonId];
            id = currentButtonId;
        }
        else
        {
            buttonObj = Instantiate(buttonPrefab, canvasTransform);
            buttonObj.name = name;
            id = System.Guid.NewGuid().ToString();
            buttons[id] = buttonObj;
        }
        Debug.Log(color);
        ButtonData data = new ButtonData
        {
            id = id,
            name = name,
            position = pos,
            size = size,
            functionData = programName,
            color = color,
            picturepath = picPath
        };

        buttonObj.GetComponent<WizardButton>().Init(data);
        var index = buttonDataList.FindIndex(d => d.id == id);
        Debug.Log(index);
        if (index > -1)
            buttonDataList[index] = data;
        else
            buttonDataList.Add(data);

        SaveButtons();
        infoPanel.SetActive(false);
        currentButtonId = "";
    }

    public void DeleteButton()
    {
        Destroy(buttons[currentButtonId]);
        buttons.Remove(currentButtonId);
        buttonDataList.RemoveAll(d => d.id == currentButtonId);
        SaveButtons();
    }

    public void UpdatePositionFromDrag(string id, Vector2 newPos)
    {
        if (buttons.TryGetValue(id, out GameObject btn))
        {
            RectTransform rt = btn.GetComponent<RectTransform>();
            rt.anchoredPosition = newPos;

            var data = buttonDataList.Find(d => d.id == id);
            if (data != null)
            {
                data.position = newPos;
                SaveButtons();
            }
        }
    }

    public void BrowsePicture()
    {
        var extension = new ExtensionFilter("Image Files", "jpg", "png");
        var paths = StandaloneFileBrowser.OpenFilePanel("Select Image", "", new ExtensionFilter[] { extension }, false);
        if (paths.Length > 0)
        {
            picturePath.text = paths[0].Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\n", "\\n").Replace("\r", "\\r");
        }
    }

    void SaveButtons()
    {
        string json = JsonUtility.ToJson(new ButtonDataWrapper { buttons = buttonDataList }, true);
        File.WriteAllText(savePath, json);
    }

    void LoadButtons()
    {
        if (!File.Exists(savePath)) return;

        string json = File.ReadAllText(savePath);
        var wrapper = JsonUtility.FromJson<ButtonDataWrapper>(json);
        foreach (var data in wrapper.buttons)
        {
            GameObject buttonObj = Instantiate(buttonPrefab, canvasTransform);
            buttonObj.GetComponent<WizardButton>().Init(data);
            buttons[data.id] = buttonObj;
            buttonDataList.Add(data);
        }
    }

    void UndoDrag()
    {
        var currentbutton = buttons[currentButtonId].GetComponent<WizardButton>();
        currentbutton.BackToLastPosition();
    }


    public RectTransform imageToMove;
    public float moveSpeed = 100f;
    public float acceleration = 300f;

    private Coroutine moveRoutine;
    public void MoveImageYToButton(float targetY)
    {
        if (imageToMove == null) 
            return;
        if (moveRoutine != null)
            StopCoroutine(moveRoutine);

        moveRoutine = StartCoroutine(SmoothMoveY(targetY));
    }
    private IEnumerator SmoothMoveY(float targetY)
    {
        float currentSpeed = 0f;
        float threshold = 0.1f;

        //UIManager.main.StatusText.text = $"Moving";
        while (Mathf.Abs(imageToMove.localPosition.y - targetY) > threshold)
        {
            float direction = Mathf.Sign(targetY - imageToMove.localPosition.y);
            currentSpeed += acceleration * Time.deltaTime;
            currentSpeed = Mathf.Min(currentSpeed, moveSpeed);
            float moveStep = direction * currentSpeed * Time.deltaTime;

            Vector3 pos = imageToMove.localPosition;
            pos.y += moveStep;

            if ((direction > 0 && pos.y > targetY) || (direction < 0 && pos.y < targetY))
                pos.y = targetY;

            imageToMove.localPosition = pos;
            yield return null;
        }

        //UIManager.main.StatusText.text = $"Free";

        Vector3 finalPos = imageToMove.localPosition;
        finalPos.y = targetY;
        imageToMove.localPosition = finalPos;

        moveRoutine = null;
    }
#if UNITY_EDITOR
    [MenuItem("Tools/Save Current Button")]
    private static void LoadUIDataInEditMode()
    {
        var buttonParent = GameObject.Find("Buttons").transform;

        var DataList = new List<ButtonData>();
        for (int i = 0; i < buttonParent.childCount; i++)
        {
            var rt = buttonParent.GetChild(i).GetComponent<RectTransform>();
            var pos = rt.anchoredPosition;
            var size = rt.sizeDelta;
            var id = System.Guid.NewGuid().ToString();
            var name = rt.GetComponentInChildren<TMP_Text>().text;
            var color = rt.GetComponent<Image>().color;
            //Debug.Log(pos);
            ButtonData data = new ButtonData
            {
                id = id,
                name = name,
                position = pos,
                size = size,
                functionData = name,
                color = color,
                picturepath = ""
                
            };
            DataList.Add(data);
        }

        string json = JsonUtility.ToJson(new ButtonDataWrapper { buttons = DataList }, true);
        var savePath = Path.Combine(Application.persistentDataPath, "buttons.json");
        File.WriteAllText(savePath, json);
        Debug.Log("Buttons write");
    }
#endif
}

[System.Serializable]
public class ButtonData
{
    public string id;
    public string name;
    public string functionData;
    public Vector2 position;
    public Vector2 size;
    public Color color;
    public string picturepath = "";
}

[System.Serializable]
public class ButtonDataWrapper
{
    public List<ButtonData> buttons;
}