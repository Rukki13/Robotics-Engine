using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public class testVLMarker : MonoBehaviour
{

    public Transform vLMarkerTransform;
    public static testVLMarker main;

    public Transform ParentLines;
    public GameObject LinePrefab;


    public bool showLineOnScene = true;
    public float maxDistanceSearchPoints = 5;
    public float maxDistanceBetweenNextPoint = 0.15f;
    public int numberPointsInValidLine = 15;
    public int numberPointforFilter = 5;
    public float minlengthVLMarker = 0.2f;
    public float maxLengthVLMarker = 0.5f;
    public float minlengthVMarker = 0.05f;
    public float maxLengthVMarker = 0.3f;
    public float anglePartOneVLMarker = 30;
    public float anglePartTwoVLMarker = 60;
    public float thresholdAnglesVLmarker = 20;
    public float toleranceDistanceOldMarker;

    private void Awake()
    {
        main = this;
    }

    // Start is called before the first frame update
    void Start()
    {
        maxDistanceBetweenNextPoint = 0.02f;
        numberPointforFilter = 4;


    }




    //public List<Line> lines = new List<Line>();

    [System.Serializable]
    public class Line
    {
        public List<Vector3> points = new List<Vector3>();
        public Vector3 midpoint = Vector3.zero;
        //public float m;
        //public float h;
        public Line(Vector2 pointA, Vector2 pointB)
        {
            points = new List<Vector3>();
            points.Add(new Vector3(pointA.x, 0, pointA.y));
            points.Add(new Vector3(pointB.x, 0, pointB.y));

            //var cons = main.FineConstantsLine(pointA, pointB);
            //m = cons.x;
            //h = cons.y;
        }

        public Line(Vector2 pointA)
        {
            points = new List<Vector3>();
            points.Add(new Vector3(pointA.x, 0, pointA.y));

            midpoint = points[0];

            //var cons = main.FineConstantsLine(pointA, pointB);
            //m = cons.x;
            //h = cons.y;
        }



        public bool CheckNewPointV2(Vector3 pos)
        {

            if (points.Count > 0)
            {
                if (Vector3.Distance(points[points.Count - 1], pos) < main.maxDistanceBetweenNextPoint)
                {
                    midpoint = (midpoint * points.Count + pos) / (points.Count + 1);
                    points.Add(pos);
                    
                    return true;
                }
                else if (Vector3.Distance(points[0], pos) < main.maxDistanceBetweenNextPoint)
                {
                    midpoint = (midpoint * points.Count + pos) / (points.Count + 1);
                    points.Insert(0, pos);
                    return true;
                }
                else
                    return false;
            }
            else
                return false;
        }
    }





    
}
