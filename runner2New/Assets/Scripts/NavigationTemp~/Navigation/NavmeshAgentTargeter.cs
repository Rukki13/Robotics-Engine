using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
public class NavmeshAgentTargeter : MonoBehaviour
{

    public bool setTarget;
    public Transform target;
    public NavMeshAgent agent;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if(agent == null) {
            agent = GetComponent<NavMeshAgent>();
        }   
        if (setTarget) {
            setTarget = false;
            agent.destination = target.position;
        }
        var path = agent.path.corners;
        for (int i = 0; i < path.Length -1; i++) {
            Debug.DrawLine(path[i], path[i + 1], Color.blue);
        }
    }
}
