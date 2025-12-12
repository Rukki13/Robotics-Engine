using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class RobotComponentInspector : MonoBehaviour
{

    private static RobotComponentInspector _main;
    public static RobotComponentInspector main {
        get {
            if (_main == null) {
                _main = FindObjectOfType<RobotComponentInspector>(true);
            }
            return _main;
        }
    }
    public UIComponentConfiguration componentConfigurationPrefab;

    public RobotTransform displayedRobotTransform;

    public List<UIComponentConfiguration> displayedComponents = new List<UIComponentConfiguration>();

    public Transform content;

    private void Update() {
        
        if(EnvironmentView.main.selectedRobotTransform != displayedRobotTransform) {
            displayedRobotTransform = EnvironmentView.main.selectedRobotTransform;

            for (int i = 0; i < displayedComponents.Count; i++) {
                Destroy(displayedComponents[i].gameObject);
            }
            displayedComponents.Clear();


            if(displayedRobotTransform != null){
                {
                    var newConfig = Instantiate(componentConfigurationPrefab, content);
                    newConfig.InitalizeInspector(displayedRobotTransform);
                    displayedComponents.Add(newConfig);
                }

                for (int i = 0; i < displayedRobotTransform.components.Count; i++) {
                    var component = displayedRobotTransform.components[i];
                    if (!displayedComponents.Select(val => val.component).Contains(component)) {
                        var newConfig = Instantiate(componentConfigurationPrefab, content);
                        newConfig.InitalizeInspector(component);
                        displayedComponents.Add(newConfig);
                    }
                }
            }
           

            
        }


        for (int i = 0; i < displayedComponents.Count; i++) {
            displayedComponents[i].ReadValueFromSource(displayedComponents[i].component);
        }



    }



}
