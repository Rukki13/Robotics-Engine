using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestOdoReceiver : MonoBehaviour, IOdometryReceiver {

    public List<Vector2> positions = new List<Vector2>();
    public void SetOdometry(Vector2 pos, float rot, Vector2 linearVel, float angularVel) {
        positions.Add(pos);
    }

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {

        if(positions.Count > 1000) {
            positions.RemoveRange(0, positions.Count - 1000);
        }
        for (int i = 0; i < positions.Count - 1; i++) {
            Debug.DrawLine(positions[i].AsVector3(), positions[i + 1].AsVector3(), Color.red);
        }
    }
}
