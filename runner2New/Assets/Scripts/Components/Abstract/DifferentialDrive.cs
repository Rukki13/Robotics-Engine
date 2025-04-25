using Navigation;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using UnityEngine;

public abstract class DifferentialDrive : MonoBehaviour {
    public float maxLinearVelocity = 2;

    [Header("Settings")]
    public float wheelRadius;
    public float wheelDistance;
    public float gearRatio;
    public float sendTargetVelocityInterval;


    [Header("Target")]
    public float targetLinear;
    public float targetAngular;

    public float targetRpmRight;
    public float targetRpmLeft;
    [Header("Target")]
    public float linearCurrent;
    public float angularCurrrent;

    public int actualVelR;
    public int actualVelL;

    public List<MonoBehaviour> odometryReceivers = new List<MonoBehaviour>();


    protected virtual void OnEnable() {
        if(File.Exists(Application.persistentDataPath + "/MaxVel.txt")) {
            try {
                maxLinearVelocity = float.Parse(File.ReadAllText(Application.persistentDataPath + "/MaxVel.txt"));
            }catch(System.Exception) { 
            }
        } else {
            File.WriteAllText(Application.persistentDataPath + "/MaxVel.txt", maxLinearVelocity.ToString());
        }

        sendTargetVelocityThread?.Abort();
        sendTargetVelocityThread = new Thread(SendTargetVelocityLoop);
        sendTargetVelocityThread.Start();
    }
    
    protected virtual void OnDisable() {
        sendTargetVelocityThread?.Abort();
    }
    protected virtual void OnApplicationQuit() {
        sendTargetVelocityThread?.Abort();
    }
    private Thread sendTargetVelocityThread;

    private void SendTargetVelocityLoop() {
        while (true) {
            try {
                SentTargetVelocity();
            }catch(Exception e) {
                Debug.LogException(e);
            }
            Thread.Sleep(Mathf.RoundToInt(sendTargetVelocityInterval * 1000));
        }
    }
    public Vector2 odoPos = Vector2.zero;
    public float odoRot = 0;
   



    public void SetTargetVelocity(float linear, float angular) {
        if (float.IsNaN(linear) || float.IsNaN(angular)) {
            NavigationAgent.main.LogEvent("Differential drive Velocits is NAN " + linear + " " + angular);
            linear = 0;
            angular = 0;
        }
        if (Mathf.Abs(linear) > maxLinearVelocity) {
            float velPerc = Mathf.Abs(maxLinearVelocity / linear);
            linear *= velPerc;
            angular *= velPerc;
        }
        targetLinear = linear;
        targetAngular = -angular;
       
        VelocityToRpm(targetLinear, targetAngular, out targetRpmLeft, out targetRpmRight);
        

        linearCurrent = targetLinear;
        angularCurrrent = targetAngular;
    }
    public void SetTargetRpm(float rpmRight, float rpmLeft) {
        if (float.IsNaN(rpmRight) || float.IsNaN(rpmLeft)) {
            NavigationAgent.main.LogEvent("Differential drive rpm is NAN " + rpmLeft + " " + rpmRight);
            rpmLeft = 0;
            rpmRight = 0;
        }
        targetRpmLeft = rpmLeft;
        targetRpmRight = rpmRight;
        RpmToVelocity(rpmLeft, rpmRight, out targetLinear, out targetAngular);
        linearCurrent = targetLinear;
        angularCurrrent = targetAngular;
    }

    protected abstract void SentTargetVelocity();

    public float VelocityToRpm(float velocity) {
        return (velocity / (wheelRadius * 2 * Mathf.PI)) * 60 / gearRatio;
    }

    public void VelocityToRpm(float linearVelocity, float angularVelocity, out float rpmLeft, out float rpmRight) {
        float steerCircle = Mathf.PI * wheelDistance;
        float rps = angularVelocity / (Mathf.PI * 2);

        float differentialVel = steerCircle * rps;
        float targetVelRight = -linearVelocity + differentialVel;
        float targetVelLeft = -linearVelocity - differentialVel;

        rpmRight = (targetVelRight / (wheelRadius * 2 * Mathf.PI)) * 60 / gearRatio;
        rpmLeft = (targetVelLeft / (wheelRadius * 2 * Mathf.PI)) * 60 / gearRatio;
    }

    public void RpmToVelocity(float rpmLeft, float rpmRight, out float linear, out float angular) {
        float steerCircle = Mathf.PI * wheelDistance;

        float velRight = (rpmRight * gearRatio / 60) * (wheelRadius * 2 * Mathf.PI);
        float velLeft = (rpmLeft * gearRatio / 60) * (wheelRadius * 2 * Mathf.PI);


        linear = (velLeft + velRight) / 2;
        float differentialVel = velRight - linear;
        float rps = differentialVel / steerCircle;
        angular = rps * (Mathf.PI * 2);
        linear = -linear;
        angular = -angular;
    }
}
