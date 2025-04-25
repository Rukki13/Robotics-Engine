using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LimitTCP : MonoBehaviour
{
    [Header("Settings")]
    public float radius = 1.5f;
    public Transform tcp;
    public Transform simTCP;

    public Tru3DInverseKinematics ik;

    public Transform tool;

    public bool followSim = false;
    public bool toolLimit = true;

    public float maxDistanceDelta = 1, maxRotDelta = 1;

    [Header("References")]
    public GameObject sphere;
    public Material SphereMat;
    private MeshRenderer mr;
    private Color currentColor;

    private void Start()
    {
        if (!Application.isPlaying) return;

        //Visual Limit
        var s = Instantiate(sphere, transform);
        s.transform.localScale = Vector3.one * radius * 2;

        mr = s.GetComponent<MeshRenderer>();
        mr.sharedMaterial = SphereMat;
        
        currentColor = SphereMat.color;
        currentColor.a = 0;

        mr.material.color = currentColor;
    }

    Vector3 lastPosition;

    private void Update()
    {
        if (!Application.isPlaying) return;

        if (!followSim) return;

        Vector3 offset = simTCP.position - transform.position;

        offset = offset.normalized * Mathf.Min(offset.magnitude, radius);

        tcp.position = Vector3.MoveTowards(tcp.position, transform.position + offset, maxDistanceDelta * Time.deltaTime);
        lastPosition = tcp.position;

        tcp.rotation = Quaternion.RotateTowards(tcp.rotation, simTCP.rotation, maxRotDelta * Time.deltaTime);

        //Visual Limit
        currentColor.a = Mathf.Clamp01(Mathf.Pow(offset.magnitude / radius, 25)) * 0.5f;
        mr.material.color = currentColor;
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying) return;

        if((tool.position - transform.position).magnitude > radius && lastPosition != Vector3.zero && toolLimit)
        {
            Debug.Log("<b>Stop TCP</b>");
            tcp.position = lastPosition;
        }
    }

    //Editor Visual
#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0, 0, 1, 0.25f);
        Gizmos.DrawSphere(transform.position, radius);
    }
#endif
}
