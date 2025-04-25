using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class JointsControl : MonoBehaviour
{
    public Slider[] JointSliders;

    public JointController[] jointControllers;
    public TMPro.TMP_InputField[] ManualInput;

    public Transform JointList;
    public Transform Robot;

    public float[] jointvalues = new float[6] { 0, 0, 0, 0, 0, 0};

    float speed;

    public bool TCPMode;

    public static JointsControl main;

    private void Awake()
    {
        main = this;
    }

    private void Start()
    {
        GetJointSliders();
        //GetJointController();
    }

    public void GetJointController()
    {
        jointControllers = Robot.GetComponentsInChildren<JointController>();
        int count = jointControllers.Length;
        for(int i = count; i < 6; i++)
        {
            JointSliders[i].gameObject.SetActive(false);
        }
    }

    void GetJointSliders()
    {
        //JointSliders = JointList.GetComponentsInChildren<Slider>();
        //ManualInput = JointList.GetComponentsInChildren<TMPro.TMP_InputField>();
        foreach(var slider in JointSliders)
        {
            //slider.onValueChanged.AddListener(delegate { SetJointValue(); });
        }
    }

    public void SetSliderLimits(float[] min, float[] max)
    {
        for (int i = 0; i < jointControllers.Length; i++)
        {
            JointSliders[i].minValue = min[i];
            JointSliders[i].maxValue = max[i];

        }
    }

    private void Update()
    {
        if(TCPMode)
        {
            UpdateJointValue();
        }
    }

    public void SetJointValue()
    {
        for (int i = 0; i < jointControllers.Length; i++)
        {
            //jointControllers[i].SetRotation(JointSliders[i].value);
            //jointvalues[i] = JointSliders[i].value;
            //ManualInput[i].SetTextWithoutNotify(JointSliders[i].value.ToString("F2"));
        }
    }

    public void UpdateJointValue()
    {
        for (int i = 0; i < jointControllers.Length; i++)
        {
            //JointSliders[i].SetValueWithoutNotify(Robot.GetComponent<Tru3DInverseKinematics>().currentjointvalue[i]);
            //jointvalues[i] = JointSliders[i].value;
            //ManualInput[i].SetTextWithoutNotify(JointSliders[i].value.ToString("F2"));
        }
    }

    public float[] GetJointValue()
    {
        List<float> joints = new List<float>();
        for (int i = 0; i < jointControllers.Length; i++)
            joints.Add(Robot.GetComponent<Tru3DInverseKinematics>().currentjointvalue[i]);

        return joints.ToArray();
    }

    public void ChangeColor(Color color)
    {
        for (int i = 0; i < jointControllers.Length; i++)
        {
            jointControllers[i].ChangeColor(color);
        }
    }
}
