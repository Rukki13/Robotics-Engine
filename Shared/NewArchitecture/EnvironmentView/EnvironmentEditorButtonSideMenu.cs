using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using static RobotDevice;
using static UnityEngine.GraphicsBuffer;

public class EnvironmentEditorButtonSideMenu : MonoBehaviour
{
    public static EnvironmentEditorButtonSideMenu main;
    public RectTransform editMenu;

    public UIComponentConfiguration componentConfigurationPrefab;


    public EnvironmentEditorButton buttonPrefab;


    public List<EnvironmentEditorButton> currentButtons = new List<EnvironmentEditorButton>();

     
    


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
            if (Input.GetKeyDown(KeyCode.Delete)) {
                OnClickDelete();
            }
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
            }, OptionPopupType.Cancel),
            new DefaultPopup.PopupOption("Save", delegate () {
                configUI.ApplyValueToTarget(target);
                target.SetDirty();
                return true;
            }, OptionPopupType.Accept)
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
                }, OptionPopupType.Cancel),
                new DefaultPopup.PopupOption("Ok",
                delegate () {
                    EnvironmentManager.main.activeEnvironment.DeleteEnvironmentObject(target as EnvironmentObject);
                    //EnvironmentManager.main.activeEnvironment.Commit(new RobotEnvironment.EnvironmentCommit(new List<RobotComponent>() { }, new List<string>(), OwnerShipManager.OwnershipId), delegate (RobotEnvironment.EnvironmentCommit commit, bool succes) {

                    //});
                    return true;

                },  OptionPopupType.Accept) 
        });
    }




    public void RegisterEditors(List<CustomRobotEditor> customEditors) {
        if(customEditors == null) { return; }
        for (int i = 0; i < customEditors.Count; i++) {
            var current = Instantiate(buttonPrefab, editMenu);
            currentButtons.Add(current);
            current.Initialize(customEditors[i]);

        }
    }



    public void ClearEditors() {
        for (int i = 0; i < currentButtons.Count; i++) {
            Destroy(currentButtons[i].gameObject);
        }
        currentButtons.Clear();
    }

}
