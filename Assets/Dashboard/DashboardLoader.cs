using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DashboardLoader : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    bool loaded = false;
    public void ToggleLoad() {
        if (loaded) {
            UnLoad();
        } else {
            Load();
        }
            loaded = !loaded;
    }
    public Scene scene;
    public void Load() {
        scene = SceneManager.LoadScene("ShelfDashboard", new LoadSceneParameters() { loadSceneMode = LoadSceneMode.Additive});
    }
    public void UnLoad() {
        SceneManager.UnloadSceneAsync(scene);
    }

}
