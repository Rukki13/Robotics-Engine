using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BackupListItemUI : MonoBehaviour {
    public string backupName;
    public TMPro.TMP_Text backupNameText;
    public void Initialize(string backupName) {
        this.backupName = backupName;
        backupNameText.text = backupName;
    }
   

    public void Restore() {
        AgvClient.main.StartCoroutine(AgvClient.main.RestoreBackup(backupName, delegate(bool suc, bool success) {
            if (success) {
                GeneralPopup.main.Show($"Restored", $"Restored backup '{backupName}' successfully");
            } else {
                GeneralPopup.main.Show($"Error", $"Failed to restore backup");
            }
        }));
    }
}
