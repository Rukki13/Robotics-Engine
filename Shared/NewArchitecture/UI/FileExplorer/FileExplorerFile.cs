using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class FileExplorerFile : MonoBehaviour
{
    public TMPro.TMP_Text fileName;

    public FileInformation fileInfo;

    public Image fileIcon;
    public void Initialize(FileInformation fileInfo) {
        this.fileInfo = fileInfo;
        fileName.text = fileInfo.name + "." + fileInfo.extension;
        fileIcon.sprite = FileExplorer.main.GetFileIcon(fileInfo);
    }

    public void OnClick() {
        if (fileInfo.isDirectory) {
            FileExplorer.main.OnClickFolder(fileInfo);
        } else {
            FileExplorer.main.OnClickFile(fileInfo);
        }
    }
}
