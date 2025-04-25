using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;


public class LoopUI : CommandUI<LoopCommand> {

    public RectTransform childContainer;

    public TMP_InputField loopCount;
    public override MissionCommand Compile() {

        crommad.loopCount = int.Parse(loopCount.text);
        crommad.coimmands.Clear();
        for (int i = 0; i < childContainer.childCount; i++) {
            var cmd = childContainer.GetChild(i).GetComponent<CommandUI>();
            if (cmd != null) {
                crommad.coimmands.Add(cmd.Compile());
            }
        }
        return crommad;
    }

    public override void Decompile(MissionCommand cmd) {
        _command = cmd;
        loopCount.text = crommad.loopCount.ToString();

        for (int i = 0; i < crommad.coimmands.Count; i++) {
            var currentCmd = crommad.coimmands[i];
            var cmdUI = Instantiate(MissionEditor.main.GetPrefab(currentCmd), childContainer);
            cmdUI.Decompile(currentCmd);
        }
    }
}

