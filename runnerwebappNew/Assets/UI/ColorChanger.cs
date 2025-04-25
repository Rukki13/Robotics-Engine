using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[ExecuteInEditMode]
public class ColorChanger : MonoBehaviour
{

    public bool find;
    public Color searchColor;
    public Color replacementColor;
    public List<Image> matches = new List<Image>();
    public bool addClass;
    public bool changePrefabs;
    public string classToAdd;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (find) {
            find = false;
            matches = FindObjectsOfType<Image>(true).Where(val => ((Color)(Color32)val.color) == ((Color)(Color32)searchColor)).ToList();
            if (changePrefabs) {
#if UNITY_EDITOR
                var assets = AssetDatabase.FindAssets("t:prefab").Select(val => AssetDatabase.GUIDToAssetPath(val)).Where(val => !val.StartsWith("Assets/Shared/")).ToList();
                for (int i = 0; i < assets.Count; i++) {
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(assets[i]);
                    matches.AddRange(asset.GetComponentsInChildren<Image>(true).Where(val => ((Color)(Color32)val.color) == ((Color)(Color32)searchColor)).ToList());
                }
#endif
            }

        }
        if(addClass) {
            addClass = false;

           

            for (int i = 0; i < matches.Count; i++) {
                //matches[i].color = replacementColor;
                if (!matches[i].TryGetComponent<StyledElement>(out var styleComponent)) {
                    styleComponent = matches[i].gameObject.AddComponent<StyledElement>();
                }
                if (!styleComponent.styles.Contains(classToAdd)) {
                    styleComponent.styles.Add(classToAdd);
                }
            }
            
        }
    }
}
