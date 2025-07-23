using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NewPathFollowing : MonoBehaviour
{




    public List<Vector2> pathPoints = new List<Vector2>();

    public bool start;
    public int currentIndex;





    private void Update() {

        if (start) {
            currentIndex = 0;
        }

        var lastPoint = pathPoints[currentIndex];
        var newPoint = pathPoints[currentIndex + 1];


        



    }

   




    public class NavMap {
        public Texture2D baseMap;


    }










}
