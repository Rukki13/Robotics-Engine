using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BurgerMenu : MonoBehaviour
{
    public GameObject DashImage;

    public void Toggle()
    {
        gameObject.SetActive(!gameObject.activeSelf);
    }

    public void OpenDash()
    {
        DashImage.SetActive(true);
    }

    public void SelectStartProgram()
    {
        FileExplorer.main.ShowSelect("Select Start Program", "Programs", new string[] { "tpp" }, delegate (string path)
        {
            path = path.Substring("Programs/".Length);
            path = path.Substring(0, path.Length - 4);
            PlayerPrefs.SetString("StartProgram", path);
            PlayerPrefs.Save();
            Debug.Log($"Saved {path} as starting program");
        }
        );
    }
}
