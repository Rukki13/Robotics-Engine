using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BuzzwireControll : MonoBehaviour
{

    public bool isEnabled;
    public Transform cameraTransform;
    public Transform buzzwireTool;
    public PointCloundFromDepth pcfd;
    public Transform baseTransform;
    public Transform roi;
    public float roiRadius;
    public Mesh roiMesh;
    public MeshFilter roiPoints;

    // Start is called before the first frame update
    void Start()
    {
        main = this;
        roiMesh = new Mesh();
        roiMesh.MarkDynamic();
        roiPoints.mesh = roiMesh;

    }
    [Range(0,10)]
    public float speed = 0.1f;
    public Vector3 DEBUGPoint;
    public Vector3 DebugRot;
    [Range(-0.1f,0.1f)]
    public float udv;
    [Range(0,10)]
    public float angleVel;

    
    public float maxErrorAngle = 10;
    public float maxErrorPos = 0.015f;
    public float yRot;
    public Vector3 accstart;
    public Vector3 currentAcc;
    public Vector3 currentAccNormal;
    public int accCount;
    public List<Vector3> accList;
    public List<Vector3> accNormalList;
    private void OnEnable() {
        accstart = buzzwireTool.position;
        currentAcc = Vector3.zero;
        accCount = 0;
        accList.Clear();
        accNormalList.Clear();
       // accList.Add(buzzwireTool.position);
    }
    public float accStepSize = 0.01f;

    public static BuzzwireControll main;
    // Update is called once per frame
    void Update()
    {
        if (!isEnabled) {
            return;
        }
        //var filtered = pcfd.mesh.vertices.Where(val => val.magnitude > 0.1);
        //Vector3 roiCenter = cameraTransform.worldToLocalMatrix.MultiplyPoint(roi.position);
        //float roiSqrRadius = roiRadius * roiRadius;
        //Vector3[] roiPoints = filtered.Where(val => (val - roiCenter).sqrMagnitude < roiSqrRadius).Select(val => cameraTransform.localToWorldMatrix.MultiplyPoint(val)).ToArray();
        //Vector3[] roiLocalPoints = roiPoints.Select(val => roi.worldToLocalMatrix.MultiplyPoint(val)).ToArray();
        //Vector3[] roiToolPoints = roiPoints.Select(val => buzzwireTool.worldToLocalMatrix.MultiplyPoint(val)).ToArray();
        //roiMesh.Clear();
        //roiMesh.vertices = roiLocalPoints;
        //roiMesh.SetIndices(Enumerable.Range(0, roiPoints.Length).ToArray(), MeshTopology.Points, 0);
        //
        //
        //Vector3 roiMid = new Vector3(roiToolPoints.Average(val => val.x), roiToolPoints.Average(val => val.y), roiToolPoints.Average(val => val.z));
        //Vector3[] roiUpper = roiToolPoints.Where(val => val.y > roiMid.y).ToArray();
        //Vector3[] roiLower = roiToolPoints.Where(val => val.y < roiMid.y).ToArray();
        //Vector3 roiNormal = (new Vector3(roiUpper.Average(val => val.x), roiUpper.Average(val => val.y), roiUpper.Average(val => val.z))
        //                    - new Vector3(roiLower.Average(val => val.x), roiLower.Average(val => val.y), roiLower.Average(val => val.z))).normalized;
        //Vector3 relBase = buzzwireTool.worldToLocalMatrix.MultiplyPoint(baseTransform.position);
        //
        //DebugRot = new Vector3(Vector2.SignedAngle(new Vector2(0, 1), new Vector2(roiNormal.z, roiNormal.y)), Vector2.SignedAngle(new Vector2(relBase.x, relBase.z), new Vector2(0, -1)), Vector2.SignedAngle(new Vector2(0, 1), new Vector2(roiNormal.x, roiNormal.y)));
        //
        //Vector3 wp = new Vector3(roiPoints.Average(val => val.x), roiPoints.Average(val => val.y), roiPoints.Average(val => val.z));
        //Vector3 localPoint = buzzwireTool.worldToLocalMatrix.MultiplyPoint(wp);
        //Vector3 wn = buzzwireTool.TransformDirection(roiNormal);
        DetectLine(pcfd.mesh.vertices, out Vector3 worldPosition, out Vector3 worldNormal);
        if (udv > 0) {
            AccumulateLine(worldPosition, worldNormal);
        }
      
       

        Debug.DrawLine(Vector3.zero, worldPosition);
        Debug.DrawRay(worldPosition, worldNormal * 0.05f, Color.red);
        if (CheckLine(ref worldPosition, ref worldNormal)) {
            
        }

        Vector3 localPoint = buzzwireTool.worldToLocalMatrix.MultiplyPoint(worldPosition);
        Vector3 localNormal = buzzwireTool.InverseTransformDirection(worldNormal);


        Vector3 relBase = buzzwireTool.worldToLocalMatrix.MultiplyPoint(baseTransform.position);

        DebugRot = new Vector3(Vector2.SignedAngle(new Vector2(0, 1), new Vector2(localNormal.z, localNormal.y)), Vector2.SignedAngle(new Vector2(relBase.x, relBase.z), new Vector2(0, -1)), Vector2.SignedAngle(new Vector2(0, 1), new Vector2(localNormal.x, localNormal.y)));




        var positionControll = -localPoint * speed;
        positionControll.y = udv * Mathf.Clamp01(1 - Mathf.Max(Mathf.Abs(DebugRot.x), Mathf.Max(Mathf.Abs(DebugRot.y), Mathf.Abs(DebugRot.z))) / maxErrorAngle) * Mathf.Clamp01(1 - Mathf.Max(Mathf.Abs(localPoint.x), Mathf.Abs(localPoint.z)) / maxErrorPos);
        DEBUGPoint = positionControll;




        for (int i = 0; i < accList.Count -1; i++) {
            Debug.DrawLine(accList[i], accList[i + 1], Color.blue);
        }
       KinovaModule.main.ManualMove(new float[] { positionControll.x, -positionControll.y, -positionControll.z, -angleVel * DebugRot.x, -angleVel * DebugRot.y, -angleVel * DebugRot.z });
    }

    public void DetectLine(Vector3[] pointcloud, out Vector3 worldPosition, out Vector3 worldNormal) {
        var filtered = pointcloud.Where(val => val.magnitude > 0.1);
        Vector3 roiCenter = cameraTransform.worldToLocalMatrix.MultiplyPoint(roi.position);
        float roiSqrRadius = roiRadius * roiRadius;
        Vector3[] roiPoints = filtered.Where(val => (val - roiCenter).sqrMagnitude < roiSqrRadius).Select(val => cameraTransform.localToWorldMatrix.MultiplyPoint(val)).ToArray();
        Vector3[] roiLocalPoints = roiPoints.Select(val => roi.worldToLocalMatrix.MultiplyPoint(val)).ToArray();
        Vector3[] roiToolPoints = roiPoints.Select(val => buzzwireTool.worldToLocalMatrix.MultiplyPoint(val)).ToArray();
        roiMesh.Clear();
        roiMesh.vertices = roiLocalPoints;
        roiMesh.SetIndices(Enumerable.Range(0, roiPoints.Length).ToArray(), MeshTopology.Points, 0);


        Vector3 roiMid = new Vector3(roiToolPoints.Average(val => val.x), roiToolPoints.Average(val => val.y), roiToolPoints.Average(val => val.z));
        Vector3[] roiUpper = roiToolPoints.Where(val => val.y > roiMid.y).ToArray();
        Vector3[] roiLower = roiToolPoints.Where(val => val.y < roiMid.y).ToArray();
        Vector3 roiNormal = (new Vector3(roiUpper.Average(val => val.x), roiUpper.Average(val => val.y), roiUpper.Average(val => val.z))
                            - new Vector3(roiLower.Average(val => val.x), roiLower.Average(val => val.y), roiLower.Average(val => val.z))).normalized;
        Vector3 relBase = buzzwireTool.worldToLocalMatrix.MultiplyPoint(baseTransform.position);

        DebugRot = new Vector3(Vector2.SignedAngle(new Vector2(0, 1), new Vector2(roiNormal.z, roiNormal.y)), Vector2.SignedAngle(new Vector2(relBase.x, relBase.z), new Vector2(0, -1)), Vector2.SignedAngle(new Vector2(0, 1), new Vector2(roiNormal.x, roiNormal.y)));

        Vector3 wp = new Vector3(roiPoints.Average(val => val.x), roiPoints.Average(val => val.y), roiPoints.Average(val => val.z));
        Vector3 wn = buzzwireTool.TransformDirection(roiNormal);

        worldPosition = wp;
        worldNormal = wn;

    }

    public void AccumulateLine(Vector3 worldPoint, Vector3 worldNormal) {
        currentAcc += worldPoint;
        currentAccNormal += worldNormal;
        accCount++;
        if(accCount > 10) {
            if(Vector3.Dot(currentAccNormal.normalized, accstart - (currentAcc / accCount)) > accStepSize)
            if ((accstart - buzzwireTool.position).magnitude > accStepSize) {
                accList.Add(currentAcc / accCount);
                accNormalList.Add(currentAccNormal.normalized);
                currentAcc = Vector3.zero;
                currentAccNormal = Vector3.zero;
                accstart = buzzwireTool.position;
                accCount = 0;
            }
        }
        
    }
    public bool useLine;

    public bool CheckLine(ref Vector3 worldPoint, ref Vector3 worldNormal) {
        int closestPointIndex = -1;
        float closestDist = float.MaxValue;
        for (int i = 0; i < accList.Count; i++) {
            float currentDist = (buzzwireTool.position - accList[i]).magnitude;
            if(currentDist < closestDist) {
                closestPointIndex = i;
                closestDist = currentDist;
            }
        }
        if(closestPointIndex != -1) {
            Vector3 firstPoint = buzzwireTool.worldToLocalMatrix.MultiplyPoint(accList[closestPointIndex]);
            Vector3 firstNormal = buzzwireTool.InverseTransformDirection(accNormalList[closestPointIndex]);
            Vector3 prevPoint = Vector3.zero;
            Vector3 nextPoint = Vector3.zero;
            Vector3 prevNormal = Vector3.zero;
            Vector3 nextNormal = Vector3.zero;
            bool hasPrev = false;
            bool hasNext = false;

            if (closestPointIndex >= 1) {
                prevPoint = buzzwireTool.worldToLocalMatrix.MultiplyPoint(accList[closestPointIndex - 1]);
                prevNormal = buzzwireTool.InverseTransformDirection(accNormalList[closestPointIndex - 1]);
                if (Mathf.Sign(firstPoint.y) != Mathf.Sign(prevPoint.y)) {
                    hasPrev = true;
                }
            }
            if (closestPointIndex +1 < accList.Count) {
                nextPoint = buzzwireTool.worldToLocalMatrix.MultiplyPoint(accList[closestPointIndex + 1]);
                nextNormal = buzzwireTool.InverseTransformDirection(accNormalList[closestPointIndex + 1]);
                if (Mathf.Sign(firstPoint.y) != Mathf.Sign(nextPoint.y)) {
                    hasNext = true;
                }
            }
            Vector3 secondPoint;
            Vector3 secondNormal;
            if(hasNext) {
                secondPoint = nextPoint;
                secondNormal = nextNormal;
            } else if (hasPrev){
                secondPoint = prevPoint;
                secondNormal = prevNormal;
            } else {
                return false;
            }



            Vector3 localPoint = Vector3.Lerp(firstPoint, secondPoint, Mathf.Abs(firstPoint.y) / Mathf.Abs(firstPoint.y - secondPoint.y));
            Vector3 localNormal = Vector3.Lerp(firstNormal, secondNormal, Mathf.Abs(firstPoint.y) / Mathf.Abs(firstPoint.y - secondPoint.y)).normalized;
            Debug.DrawRay(buzzwireTool.localToWorldMatrix.MultiplyPoint(localPoint), buzzwireTool.TransformDirection(localNormal) * 0.05f, Color.cyan);
            if (useLine) {
                worldPoint = buzzwireTool.localToWorldMatrix.MultiplyPoint(localPoint);
                worldNormal = buzzwireTool.TransformDirection(localNormal);
            }
            return true;



        }
        return false;

    }
}
