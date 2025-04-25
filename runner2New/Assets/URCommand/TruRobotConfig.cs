using UnityEngine;
using UnityEngine.UI;

namespace TruRobotCommandUR {
    public class TruRobotConfig
    {
        // initial config
        public static RobotCommandController RobotCommandController { get { return robotCommandController; } set { robotCommandController = value; Debug.Log(string.Format("Set {0} = {1}", "robotCommandController", robotCommandController)); } }

        public static string RobotIP { get { return robotIP; } set { robotIP = value; Debug.Log(string.Format("Set {0} = {1}", "robotIP", robotIP)); } }
        public static string LocalIP { get { return localIP; } set { localIP = value; Debug.Log(string.Format("Set {0} = {1}", "localIP", localIP)); } }
        public static string SensorIP { get { return sensorIP; } set { sensorIP = value; Debug.Log(string.Format("Set {0} = {1}", "sensorIP", sensorIP)); } }

        public static float LinearFactor { get { return linearFactor; } set { linearFactor = value; Debug.Log(string.Format("Set {0} = {1}", "linearFactor", linearFactor)); } }
        public static float RotateFactor { get { return rotateFactor; } set { rotateFactor = value; Debug.Log(string.Format("Set {0} = {1}", "rotateFactor", rotateFactor)); } }
        public static float JointFactor { get { return jointFactor; } set { jointFactor = value; Debug.Log(string.Format("Set {0} = {1}", "jointFactor", jointFactor)); } }
        public static float LinearFactor6D { get { return linearFactor6D; } set { linearFactor6D = value; Debug.Log(string.Format("Set {0} = {1}", "linearFactor6D", linearFactor6D)); } }
        public static float RotateFactor6D { get { return rotateFactor6D; } set { rotateFactor6D = value; Debug.Log(string.Format("Set {0} = {1}", "rotateFactor6D", rotateFactor6D)); } }

        public static float ForceLimit { get { return forceLimit; } set { forceLimit = value; Debug.Log(string.Format("Set {0} = {1}", "forceLimit", forceLimit)); } }

        public static float[] JointLimits { get { return jointLimits; } set { jointLimits = value; Debug.Log(string.Format("Set {0} = {1}", "jointLimits", jointLimits)); } }
        public static int[] TCPLimitsT { get { return tCPLimitsT; } set { tCPLimitsT = value; Debug.Log(string.Format("Set {0} = {1}", "tCPLimitsT", tCPLimitsT)); } }
        public static float[] TCPLimitsR { get { return tCPLimitsR; } set { tCPLimitsR = value; Debug.Log(string.Format("Set {0} = {1}", "tCPLimitsR", tCPLimitsR)); } }

        public static bool OnRobotRG2 { get { return onRobotRG2; } set { onRobotRG2 = value; Debug.Log(string.Format("Set {0} = {1}", "onRobotRG2", onRobotRG2)); } }
        public static bool OnRobotTfSensor { get { return onRobotTfSensor; } set { onRobotTfSensor = value; Debug.Log(string.Format("Set {0} = {1}", "onRobotTfSensor", onRobotTfSensor)); } }

        public static bool IsUR3 { get { return isUR3; } set { isUR3 = value; Debug.Log(string.Format("Set {0} = {1}", "isUR3", isUR3)); } }
        public static bool IsESeries { get { return isESeries; } set { isESeries = value; Debug.Log(string.Format("Set {0} = {1}", "isESeries", isESeries)); } }
        public static bool IsSimulated { get { return isSimulated; } set { isSimulated = value; Debug.Log(string.Format("Set {0} = {1}", "isSimulated", isSimulated)); } }
        public static bool IsRemote { get { return isRemote; } set { isRemote = value; Debug.Log(string.Format("Set {0} = {1}", "isRemote", isRemote)); } }

        public static float CollisionReactionTime { get { return collisionReactionTime; } set { collisionReactionTime = value; Debug.Log(string.Format("Set {0} = {1}", "collisionReactionTime", collisionReactionTime)); } }
        public static float CollisionReactionSpeed { get { return collisionReactionSpeed; } set { collisionReactionSpeed = value; Debug.Log(string.Format("Set {0} = {1}", "collisionReactionSpeed", collisionReactionSpeed)); } }
        
        // backing fields
        private static RobotCommandController robotCommandController = null;

        private static string robotIP;
        private static string localIP;
        private static string sensorIP;

        private static float linearFactor;
        private static float rotateFactor;
        private static float jointFactor;
        private static float linearFactor6D;
        private static float rotateFactor6D;

        private static float forceLimit;

        private static float[] jointLimits = new float[12];
        private static int[] tCPLimitsT = new int[6];
        private static float[] tCPLimitsR = new float[6];

        private static bool onRobotRG2;
        private static bool onRobotTfSensor;

        private static bool isUR3;
        private static bool isESeries;
        private static bool isSimulated;
        private static bool isRemote;

        private static float collisionReactionTime;
        private static float collisionReactionSpeed;
    }
}
