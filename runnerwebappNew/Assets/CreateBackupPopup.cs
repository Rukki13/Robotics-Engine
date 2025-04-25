using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class CreateBackupPopup : MonoBehaviour {
    public TMP_InputField backupName;
    private void OnEnable() {
        backupName.text = "FleetBackup" + System.DateTime.Now.ToString("yyyy-MM-dd-HH-mm-ss");
    }



    public void Create() {
        if (backupName.text == "") { return; }
        if (BackupsUI.main.backupsList.Select(val => val.backupName).Contains(backupName.text)) { return; }
        gameObject.SetActive(false);
        BackupsUI.main.CreateBackup(backupName.text);
    }
}
