using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Formatters;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
public class FileExplorer : MonoBehaviour
{
    private static FileExplorer _main;
    public static FileExplorer main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<FileExplorer>(true);
            }
            return _main;
        }
    }

    public TMPro.TMP_Text title;

    public TMPro.TMP_Text navBar;
    public string currentPath;
    public SpinUI spinner;
    public TMPro.TMP_InputField searchInputField;

    public TMPro.TMP_InputField fileNameInput;
    public TMPro.TMP_Dropdown fileTypeDropdown;
    public Button refreshButton;
    public TMPro.TMP_Text okText;
    public FileExplorerMode mode;
    public string[] extensions;

    private string content;
    public enum FileExplorerMode {
        Open,
        Save,
        Select
    }
    public List<FileIconEntry> fileIcons = new List<FileIconEntry>();
    public Sprite defaultFileIcon;
    public Sprite defaultFolderIcon;
    public RectTransform container;
    public FileExplorerFile filePrefab;


    public string DEBUG_Directory;
    public string[] DEBUG_Extensions;
    public bool DEBUG_Show;
    public FileExplorerMode DEBUG_mode;

    private void OnEnable() {
        searchInputField.text = "";
    }
    private void Update() {
        if (DEBUG_Show) {
            DEBUG_Show = false;
            if(DEBUG_mode == FileExplorerMode.Open) {
                ShowOpen("DEBUG", DEBUG_Directory, DEBUG_Extensions, delegate(bool success, string content) { Debug.Log(content); });
            }
            if (DEBUG_mode == FileExplorerMode.Save) {
                ShowSave("DEBUG", DEBUG_Directory, "DebugFileName", DEBUG_Extensions, "DebugContent");
            }

        }
        if (Input.GetKeyDown(KeyCode.Return)) {
            OnClickOk();
        }
        string searchPattern = searchInputField.text.ToLower();
        FileExplorerFile[] files = container.GetComponentsInChildren<FileExplorerFile>(true);
        for (int i = 0; i < files.Length; i++) {
            if (files[i].fileInfo.name.ToLower().Contains(searchPattern) || string.IsNullOrEmpty(searchPattern)) {
                files[i].gameObject.SetActive(true);
            } else {
                files[i].gameObject.SetActive(false);
            }
        }
    }


    [Serializable]
    public class FileIconEntry {
        public string extension;
        public Sprite icon;
    }

    public Sprite GetFileIcon(FileInformation fileInfo) {

        if (fileInfo.isDirectory) {
            return defaultFileIcon;
        } else {
            FileIconEntry result = fileIcons.FirstOrDefault(val => val.extension == fileInfo.extension);
            if (result != null) {
                return result.icon;
            }else {
                return defaultFileIcon;
            }
        }
    }

    Action<bool, string> contentCallback;

  

    public void ShowOpen(string title, string directory, string[] extensions, Action<bool, string> contentCallback) {
        this.title.text = title;
        this.extensions = extensions;
        this.contentCallback = contentCallback;
        okText.text = "Open";
        mode = FileExplorerMode.Open;
        fileNameInput.text = "";
        fileTypeDropdown.options.Clear();
        fileTypeDropdown.options.Add(new TMPro.TMP_Dropdown.OptionData(string.Join(", ", extensions)));
        fileTypeDropdown.value = 0;
        fileTypeDropdown.RefreshShownValue();
        gameObject.SetActive(true);
        StartCoroutine(_ShowDirectory(directory));
    }


    Func<string, string> pathToContentCallback;
    public void ShowSaveWithCallback(string title, string directory, string fileName, string[] extensions, Func<string, string> pathToContentCallback) {
        this.title.text = title;
        this.extensions = extensions;
        this.pathToContentCallback = pathToContentCallback;
        okText.text = "Save";
        mode = FileExplorerMode.Save;
        fileTypeDropdown.options.Clear();
        for (int i = 0; i < extensions.Length; i++) {
            fileTypeDropdown.options.Add(new TMPro.TMP_Dropdown.OptionData(extensions[i]));
        }
        fileTypeDropdown.value = 0;
        fileTypeDropdown.RefreshShownValue();
        fileNameInput.text = fileName;
        gameObject.SetActive(true);
        fileNameInput.Select();
        StartCoroutine(_ShowDirectory(directory));
    }



    public void ShowSave(string title, string directory, string fileName, string[] extensions, string content) {
        pathToContentCallback = null;
        this.content = content;
        ShowSaveWithCallback(title, directory, fileName, extensions, null);
    }

    Action<string> selectedContentCallback;
    public void ShowSelect(string title, string directory, string[] extensions, Action<string> selectedContentCallback) {
        this.title.text = title;
        this.extensions = extensions;
        this.selectedContentCallback = selectedContentCallback;
        okText.text = "Select";
        mode = FileExplorerMode.Select;
        fileTypeDropdown.options.Clear();
        for (int i = 0; i < extensions.Length; i++) {
            fileTypeDropdown.options.Add(new TMPro.TMP_Dropdown.OptionData(extensions[i]));
        }
        fileTypeDropdown.value = 0;
        fileTypeDropdown.RefreshShownValue();
        gameObject.SetActive(true);
        fileNameInput.Select();
        StartCoroutine(_ShowDirectory(directory));
    }

    public void OnClickFolder(FileInformation folderInfo) {
        StartCoroutine(_ShowDirectory(Path.Combine(currentPath, folderInfo.name).Replace('\\', '/')));
    }

    public void Refresh() {
        StartCoroutine(_ShowDirectory(currentPath));
    }

    IEnumerator _ShowDirectory(string path) {
        currentPath = path;
        navBar.text = currentPath;
        spinner.Show();
        yield return Cluster.main.ListFiles(path, extensions, delegate(bool success, FileInformations files) {
            if (success) {
                container.DestroyChildren();
                for (int i = 0; i < files.files.Length; i++) {
                    Instantiate(filePrefab, container).Initialize(files.files[i]);
                }
            }
        });

        spinner.Hide();

    }

    public void OnClickFile(FileInformation fileInfo) {
        fileNameInput.text = fileInfo.name;
        if(fileTypeDropdown.options.Count(val => val.text == fileInfo.extension) > 0) {
            fileTypeDropdown.value = extensions.ToList().IndexOf(fileInfo.extension);
        } else {
            fileTypeDropdown.value = 0;
        }
    }

    string AssemblePath() {
        return Path.Combine(currentPath, fileNameInput.text + "." + fileTypeDropdown.options[fileTypeDropdown.value].text).Replace('\\', '/');
    }
    public void OnClickOk() {
        StartCoroutine(_OnClickOk());
    }

  

    public IEnumerator _OnClickOk() {
        spinner.Show();
        if (mode == FileExplorerMode.Save)
        {
            string savePath = AssemblePath();
            if (pathToContentCallback != null)
            {
                content = pathToContentCallback.Invoke(savePath);
            }
            if (content != null)
            {
                yield return Cluster.main.SaveFile(savePath, content, delegate (bool success)
                {
                    if (success)
                    {
                        Close();
                    }
                });
            }
        }
        else if (mode == FileExplorerMode.Open)
        {
            yield return Cluster.main.LoadFile(AssemblePath(), delegate (bool success, string content)
            {
                if (success)
                {
                    try
                    {
                        contentCallback.Invoke(true, content);
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                    }
                    Close();
                }
            });
        }
        else if (mode == FileExplorerMode.Select) {
            string selectPath = AssemblePath();
            selectedContentCallback.Invoke(selectPath);
            Close();
        }
        spinner.Hide();
    }


    public void OnClickDelete() {
        StartCoroutine(_OnClickDelete());
    }



    public IEnumerator _OnClickDelete() {
        string deletePath = AssemblePath();
        if (Path.HasExtension(deletePath)) {


            bool done = false;
            bool confirm = false;

            PopupManager.main.GetDefaultPopup().Show("Delete " + Path.GetFileName(deletePath), "Do you want to permanetly delete " + deletePath + "?", new List<DefaultPopup.PopupOption> {
                new DefaultPopup.PopupOption("Cancel",
                delegate () {
                    done = true;
                    return true;
                }, OptionPopupType.Cancel),
                new DefaultPopup.PopupOption("Ok",
                delegate () {
                   done = true;
                    confirm = true;
                    return true;

                },  OptionPopupType.Accept)
            });



            while (!done) {
                yield return null;
            }
            if (confirm) {
                spinner.Show();
                yield return Cluster.main.DeleteFile(deletePath, delegate (bool success, string deltename) {
                    if (success) {

                    }
                });
                spinner.Hide();

                yield return _ShowDirectory(currentPath);

            }
        }

    }

    public void Close() {
        if(mode == FileExplorerMode.Open) {
            contentCallback.Invoke(false, null);
        }

        gameObject.SetActive(false);
    }

    private void OnDisable() {
        StopAllCoroutines();
        content = null;
        contentCallback = null;
        pathToContentCallback = null;
        selectedContentCallback = null;
        spinner.Hide();
        container.DestroyChildren();


    }

    public void OnFilenameChange(string text) {
        var validFilename = FileNameHelper.MakeValidFileName(text);
        if (text != validFilename) {
            fileNameInput.text = validFilename;
        }
    }



}


public static class FileNameHelper {
    private static readonly string[] ReservedNames = {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

    public static string MakeValidFileName(string input, string replacement = "_", int maxLength = 255) {
        if (string.IsNullOrWhiteSpace(input))
            return "untitled";

        // Remove invalid characters
        var invalidChars = Regex.Escape(new string(Path.GetInvalidFileNameChars()));
        var invalidRegex = new Regex($"[{invalidChars}]+");
        string result = invalidRegex.Replace(input, replacement);

        // Trim whitespace and dots
        result = result.Trim().Trim('.');

        // Avoid reserved names
        foreach (var reserved in ReservedNames) {
            if (string.Equals(result, reserved, StringComparison.OrdinalIgnoreCase)) {
                result = "_" + result;
                break;
            }
        }

        // Avoid special cases
        if (result == "." || result == "..")
            result = result.Replace(".", "_");

        // Enforce max length
        if (result.Length > maxLength)
            result = result.Substring(0, maxLength);

        return string.IsNullOrWhiteSpace(result) ? "untitled" : result;
    }
}
