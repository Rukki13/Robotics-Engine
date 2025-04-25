using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[ExecuteInEditMode]
public class TestSerialization : MonoBehaviour
{

    public bool test;


    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
     if (test) {
            test = false;
           //Mission m = new Mission();
           //m.name = "testname";
           //m.commiands.Add(new MoveToCommand() { rotation = 123, translation = new Vector2(1.2f, 3.4f) });
           //m.commiands.Add(new MoveToCommand() { rotation = 123, translation = new Vector2(1.2f, 3.4f) });
           //m.commiands.Add(new MoveToCommand() { rotation = 123, translation = new Vector2(1.2f, 3.4f) });
           //m.commiands.Add(new MoveToCommand() { rotation = 123, translation = new Vector2(1.2f, 3.4f) });
           //m.commiands.Add(new MoveToCommand() { rotation = 123, translation = new Vector2(1.2f, 3.4f) });
           //m.commiands.Add(new MoveToCommand() { rotation = 456, translation = new Vector2(3, 4) });
           //m.commiands.Add(new IfCommand() { coimmands = new List<MissionCommand>() { new IfCommand() { coimmands = new List<MissionCommand>() { new MoveToCommand() { rotation = 0.5f } } } } });
           //
           //Debug.Log(m.Serialize());
           //Debug.Log(Mission.Deserialize(m.Serialize()).Serialize());
           //MissionEditor.main.LoadMission(m.Serialize());

        }    
    }
}
