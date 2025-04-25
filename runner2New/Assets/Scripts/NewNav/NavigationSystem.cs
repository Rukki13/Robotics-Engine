using Navigation;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class NavigationSystem : MonoBehaviour
{

    public NavigationMap2 navigationMap;

    public PathPlanning pathPlanning;
    public MotionPlanning motionPlanning;

    public Navigation.NavigationAgent agent;
    public Navigation.NavigationPath path;
    

    public void SetMap(Map map) {
        navigationMap.SetMap(map);
        pathPlanning.SetMap(navigationMap);
    }


    public void SetAgent() {

    }


    void GeneratePath(Vector2 startPos, Vector2 startDir, Vector2 targetPos, Vector2 targetDir) {


        //collision check validate 
        //solve collisions with motionplanning

    }



}
