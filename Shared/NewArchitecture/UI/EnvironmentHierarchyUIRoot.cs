using UnityEngine;

public class EnvironmentHierarchyUIRoot : MonoBehaviour
{
    private static EnvironmentHierarchyUIRoot _main;
    public static EnvironmentHierarchyUIRoot main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<EnvironmentHierarchyUIRoot>(true);
            }
            return _main;
        }
    }
    public HierarchyUIItem prefab;

    public HierarchyUIItem root;
    public Transform content;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        bool show = PlayerPrefs.GetInt("ShowHierarchy") == 1;
        gameObject.SetActive(show);
        RobotComponentInspector.main.gameObject.SetActive(show);
    }
    public void ToggleShow() {
        bool show = PlayerPrefs.GetInt("ShowHierarchy") == 1;
        show = !show;
        PlayerPrefs.SetInt("ShowHierarchy", show ? 1 : 0);
        gameObject.SetActive(show);
        RobotComponentInspector.main.gameObject.SetActive(show);

    }

    // Update is called once per frame
    void Update() {
        if (root == null) {
            if (EnvironmentManager.main.activeEnvironment == null) {
                return;
            }

            root = Instantiate(prefab, content);
            root.Initialize(EnvironmentManager.main.activeEnvironment.robotTransform);
        }


        root.UpdateHierarchy();
    }



}
