using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;
public class ProgramControlUI : MonoBehaviour
{

    public ProgramController controller;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if(controller == null) {
            controller = FindFirstObjectByType<ProgramController>();
            return;
        }
        
        UpdateUI(controller.availablePrograms, new string[] { controller.activeProgramName }.Concat(controller.queue).ToList());

        if (Input.GetKey(KeyCode.Space)) {
            Stop();
        }
    }


    public void Stop() {
        ((IProgramControll)controller).Stop();
    }

    public Transform clickableParent;
    public Transform visualParent;

    public GameObject clickablePrefab;
    public GameObject visualPrefab;

    private List<GameObject> clickablePool = new();
    private List<GameObject> visualPool = new();

    private List<string> currentClickableItems = new();
    private List<string> currentVisualItems = new();

    // Call this from Update or whenever you want to resync
    public void UpdateUI(List<string> newClickable, List<string> newVisual) {
        SyncList(newClickable, currentClickableItems, clickablePool, clickableParent, clickablePrefab, true);
        SyncList(newVisual, currentVisualItems, visualPool, visualParent, visualPrefab, false);
    }

    private void SyncList(
        List<string> newList,
        List<string> currentList,
        List<GameObject> pool,
        Transform parent,
        GameObject prefab,
        bool isClickable) {
        int count = newList.Count;

        // Update existing items or create new
        for (int i = 0; i < count; i++) {
            GameObject itemGO;
            if (i < pool.Count) {
                itemGO = pool[i];
                itemGO.SetActive(true);
            } else {
                itemGO = Instantiate(prefab, parent);
                pool.Add(itemGO);

                if (isClickable) {
                    int index = i; // capture index for the closure
                    itemGO.GetComponent<Button>().onClick.AddListener(() => OnClick(newList[index]));
                }
            }

            var text = itemGO.GetComponentInChildren<TMPro.TMP_Text>();
            if (i >= currentList.Count || text.text != newList[i]) {
                text.text = newList[i];
            }
        }

        // Hide excess items
        for (int i = count; i < pool.Count; i++) {
            pool[i].SetActive(false);
        }

        // Update current list
        currentList.Clear();
        currentList.AddRange(newList);
    }

    private void OnClick(string item) {
        Debug.Log("Clicked: " + item);

        controller.AddProgramToQueueByName(item);
        // Your custom action here
    }
}
