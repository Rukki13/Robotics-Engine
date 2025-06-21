using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;

public class UIManager : MonoBehaviour
{
    public Transform ButtonGroup;
    public TMP_Text StatusText;
    public Image shelfPicture;
    public Sprite defaultPicture;
    public bool moving;

    public static UIManager main;

    private void Awake()
    {
        main = this;
    }

    void Start()
    {

    }

    public void ShowPicture(string path)
    {
        if (File.Exists(path))
        {
            try
            {
                byte[] imageData = File.ReadAllBytes(path);
                Texture2D texture = new Texture2D(2, 2);

                if (texture.LoadImage(imageData))
                {
                    Sprite newSprite = Sprite.Create( texture,
                        new Rect(0, 0, texture.width, texture.height),
                        new Vector2(0.5f, 0.5f)
                    );
                    shelfPicture.sprite = newSprite;
                    return;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Failed to load image: " + e.Message);
            }
        }

        shelfPicture.sprite = defaultPicture;
    }


    IEnumerator Demo(int index, bool isOn)
    {
        while(moving)
        {
            yield return new WaitForSeconds(1f);
        }
        string dir = isOn ? "into" : "out";
        StatusText.text = $"moving {dir}  index {index}";
        moving = true;
        yield return new WaitForSeconds(3f);

        moving = false;
        StatusText.text = "Free";
    }

    

#if UNITY_EDITOR
    [MenuItem("Tools/Update Name Text In Edit Mode")]
    private static void LoadUIDataInEditMode()
    {
        var buttonParent = GameObject.Find("Buttons").transform;

        for (int i = 0; i < buttonParent.childCount; i++)
        {
            buttonParent.GetChild(i).GetComponentInChildren<TMP_Text>().text = "Etage " + i.ToString();
        }
    }
#endif
}
