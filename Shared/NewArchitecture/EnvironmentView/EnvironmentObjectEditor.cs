using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using static RobotDevice;
using static UnityEngine.GraphicsBuffer;

public class EnvironmentObjectEditor : MonoBehaviour
{
    public static EnvironmentObjectEditor main;
    public RectTransform editMenu;

    public UIComponentConfiguration componentConfigurationPrefab;
    private void Awake() {
        main = this;
    }
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (EnvironmentView.main.selectedComponent != null) {
            editMenu.gameObject.SetActive(true);
        } else {
            editMenu.gameObject.SetActive(false);
        }
    }
    

    public void OnClickEdit() {
        var target = EnvironmentView.main.selectedComponent;
        var popup = PopupManager.main.GetDefaultPopup();
        var configUI = Instantiate(componentConfigurationPrefab, popup.container);
        configUI.Initalize(EnvironmentView.main.selectedComponent);
        popup.Show(EnvironmentView.main.selectedComponent.name, "", new List<DefaultPopup.PopupOption>() {
            new DefaultPopup.PopupOption("Discard", delegate () {

                return true;
            }),
            new DefaultPopup.PopupOption("Save", delegate () {
                configUI.ApplyValueToTarget(target);
                EnvironmentManager.main.activeEnvironment.Commit(new RobotEnvironment.EnvironmentCommit(new List<RobotComponent>(){target }, new List<string>(), OwnerShipManager.OwnershipId), delegate(RobotEnvironment.EnvironmentCommit commit, bool succes) {

                });
                return true;
            })
        });
    }
    public void OnClickDelete() {
        
        var target = EnvironmentView.main.selectedComponent;
        if(target as EnvironmentObject == null) {
            return;
        }
        PopupManager.main.GetDefaultPopup().Show("Delete " + target.GetType() + " " + target.name, "Do you want to permanetly delete " + target.GetType() + " " + target.name + "?", new List<DefaultPopup.PopupOption> {
                new DefaultPopup.PopupOption("Cancel",
                delegate () {
                    return true;
                }),
                new DefaultPopup.PopupOption("Ok",
                delegate () {
                    EnvironmentManager.main.activeEnvironment.DeleteEnvironmentObject(target as EnvironmentObject);
                    //EnvironmentManager.main.activeEnvironment.Commit(new RobotEnvironment.EnvironmentCommit(new List<RobotComponent>() { }, new List<string>(), OwnerShipManager.OwnershipId), delegate (RobotEnvironment.EnvironmentCommit commit, bool succes) {

                    //});
                    return true;

                }) 
        });

    }


}
