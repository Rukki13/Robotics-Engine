using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class BackupsUI : MonoBehaviour {
    public static BackupsUI main;
    public BackupListItemUI backupListPrefab;
    public List<BackupListItemUI> backupsList;

    public Transform listContainer;

    private void Awake() {
        main = this;
    }

    private void OnEnable() {
        backupsList.Clear();


        AgvClient.main.StartCoroutine(AgvClient.main.GetBackupsList(delegate (bool success, List<string> backups) {
            for (int i = 0; i < backups.Count; i++) {
                var current = Instantiate(backupListPrefab, listContainer);
                current.Initialize(backups[i]);
                backupsList.Add(current);
            }
        }));

    }



    public void CreateBackup(string backupname) {
        AgvClient.main.StartCoroutine( AgvClient.main.CreateBackup(backupname, delegate(bool suc, bool success) {
            if (success) {
                var current = Instantiate(backupListPrefab, listContainer);
                current.Initialize(backupname);
                backupsList.Add(current);
            }
            if (success) {
                GeneralPopup.main.Show($"Created", $"Created backup successfully");
            } else {
                GeneralPopup.main.Show($"Error", $"Failed to create backup");
            }
        }));
        
    }

    private void OnDisable() {

        for (int i = 0; i < backupsList.Count; i++) {
            Destroy(backupsList[i].gameObject);
        }
        backupsList.Clear();
    }






}
