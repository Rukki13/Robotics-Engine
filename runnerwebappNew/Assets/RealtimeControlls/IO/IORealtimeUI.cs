using System.Collections;
using System.Collections.Generic;
using UnityEngine;



public class IORealtimeUI : RealtimeControllUI<IORealtimeInfo>
{

    public IORealtimeToggleUI toggleUIPrefab;
    public List<IORealtimeToggleUI> inputs;
    public List<IORealtimeToggleUI> outputs;
    public RectTransform inputsContainer;
    public RectTransform outputsContainer;


    // Start is called before the first frame update
    void OnEnable()
    {
        for (int i = 0; i < 8; i++) {
            var input = Instantiate(toggleUIPrefab, inputsContainer);
            input.toggle.interactable = false;
            input.Initialize(i);
            inputs.Add(input);
        }
        for (int i = 0; i < 8; i++) {
            var output = Instantiate(toggleUIPrefab, outputsContainer);
            output.Initialize(i);
            outputs.Add(output);
        }
    }

    // Update is called once per frame
    void Update()
    {
        IORealtimeControll cmd = null;
        
        for (int i = 0; i < outputs.Count; i++) {
            if (outputs[i].isDirty) {
                if(cmd == null) {
                    cmd = new IORealtimeControll();
                }

                cmd.addresses.Add(i);
                cmd.values.Add(outputs[i].toggle.isOn);
                outputs[i].isDirty = false;
            }
        }

        if(cmd != null) {
            RealtimeControllUIManager.main.AddCommand(cmd);
        }
    }

    private void OnDisable() {
        for (int i = 0; i < inputs.Count; i++) {
            Destroy(inputs[i].gameObject);
        }
        inputs.Clear();
        for (int i = 0; i < outputs.Count; i++) {
            Destroy(outputs[i].gameObject);
        }
        outputs.Clear();
    }
}
