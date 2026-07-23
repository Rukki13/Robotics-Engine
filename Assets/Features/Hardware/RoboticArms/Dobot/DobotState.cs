using System;
using UnityEngine;


public struct DobotState
{
    public ushort messageSize; // 2 bytes
    public byte[] reservedBytes_1_6b; // 6 bytes
    public ulong digitalInputs; // 8 bytes
    public ulong digitalOutputs; // 8 bytes
    public ulong robotMode; // 8 bytes
    public ulong timeStamp; // 8 bytes
    public ulong runTime; // 8 bytes
    public ulong testValue; // 8 bytes
    public byte[] reservedBytes_2_8b; // 8 bytes
    public double speedScaling; // 8 bytes
    public byte[] reservedBytes_3_16b; // 16 bytes
    public double vRobot; // 8 bytes
    public double iRobot; // 8 bytes
    public double programState; // 8 bytes
    public byte[] safetyIOIn; // 2 bytes
    public byte[] safetyIOOut; // 2 bytes
    public byte[] reservedBytes_4_76b; // 76 bytes
    public double[] qTarget; // 48 bytes
    public double[] qDTarget; // 48 bytes
    public double[] qDDTarget; // 48 bytes
    public double[] iTarget; // 48 bytes
    public double[] mTarget; // 48 bytes
    public double[] qActual; // 48 bytes
    public double[] qDActual; // 48 bytes
    public double[] iActual; // 48 bytes
    public double[] actualTCPForce; // 48 bytes
    public double[] toolVectorActual; // 48 bytes
    public double[] tCPSpeedActual; // 48 bytes
    public double[] tCPForce; // 48 bytes
    public double[] toolVectorTarget; // 48 bytes
    public double[] tCPSpeedTarget; // 48 bytes
    public double[] motorTemperatures; // 48 bytes
    public double[] jointModes; // 48 bytes
    public double[] vActual; // 48 bytes
    public byte[] handType; // 4 bytes
    public byte user; // 1 bytes
    public byte tool; // 1 bytes
    public byte runQueuedCmd; // 1 bytes
    public byte pauseCmdFlag; // 1 bytes
    public byte velocityRatio; // 1 bytes
    public byte accelerationRatio; // 1 bytes
    public byte reservedBytes_5_1b;
    public byte xYZVelocityRatio; // 1 bytes
    public byte rVelocityRatio; // 1 bytes
    public byte xYZAccelerationRatio; // 1 bytes
    public byte rAccelerationRatio; // 1 bytes
    public byte[] reservedBytes_6_2b; // 2 bytes
    public byte brakeStatus; // 1 bytes
    public byte enableStatus; // 1 bytes
    public byte dragStatus; // 1 bytes
    public byte runningStatus; // 1 bytes
    public byte errorStatus; // 1 bytes
    public byte jogStatusCR; // 1 bytes
    public byte cRRobotType; // 1 bytes
    public byte dragButtonSignal; // 1 bytes
    public byte enableButtonSignal; // 1 bytes
    public byte recordButtonSignal; // 1 bytes
    public byte reappearButtonSignal; // 1 bytes
    public byte jawButtonSignal; // 1 bytes
    public byte sixForceOnline; // 1 bytes
    public byte collisionState; // 1 bytes
    public byte armApproachState; // 1 bytes
    public byte j4ApproachState; // 1 bytes
    public byte j5ApproachState; // 1 bytes
    public byte j6ApproachState; // 1 bytes
    public byte[] reservedBytes_7_61b; // 61 bytes
    public double vibrationDisZ; // 8 bytes
    public ulong currentCommandId; // 8 bytes
    public double[] mActual; // 48 bytes
    public double load; // 8 bytes
    public double centerX; // 8 bytes
    public double centerY; // 8 bytes
    public double centerZ; // 8 bytes
    public double[] userCoordinates; // 48 bytes
    public double[] toolCoordinates; // 48 bytes
    public byte[] reservedBytes_8_8b; // 8 bytes
    public double[] sixForceValue; // 48 bytes
    public double[] targetQuaternion; // 32 bytes
    public double[] actualQuaternion; // 32 bytes
    public byte autoManualMode; // 2 bytes
    public ushort exportStatus; // 2 bytes
    public byte safetyState; // 1 bytes
    public byte safetyStateNA; // 1 bytes
    public byte[] reservedBytes_9_18b; // 18 bytes

    public const int STATE_MSG_EXPECTED_SIZE = 1440;

    public static DobotState FromBytes(byte[] msg)
    {
        ushort size = BitConverter.ToUInt16(msg, 0);

        if (msg.Length != STATE_MSG_EXPECTED_SIZE || size != STATE_MSG_EXPECTED_SIZE)
        {
            Debug.LogError($"{DateTime.Now} - Dobot: Bad Message received");
            return new();
        }

        DobotState dobotState = new();
        int idx = 0;

        dobotState.messageSize = BitConverter.ToUInt16(msg, 0);
        idx += sizeof(ushort);

        dobotState.reservedBytes_1_6b = Array.Empty<byte>();
        idx += 6;

        dobotState.digitalInputs = BitConverter.ToUInt64(msg, idx);
        idx += sizeof(ulong);

        dobotState.digitalOutputs = BitConverter.ToUInt64(msg, idx);
        idx += sizeof(ulong);

        dobotState.robotMode = BitConverter.ToUInt64(msg, idx);
        idx += sizeof(ulong);

        dobotState.timeStamp = BitConverter.ToUInt64(msg, idx);
        idx += sizeof(ulong);

        dobotState.runTime = BitConverter.ToUInt64(msg, idx);
        idx += sizeof(ulong);

        dobotState.testValue = BitConverter.ToUInt64(msg, idx);
        idx += sizeof(ulong);

        dobotState.reservedBytes_2_8b = Array.Empty<byte>();
        idx += 8;

        dobotState.speedScaling = BitConverter.ToDouble(msg, idx);
        idx += sizeof(double);

        dobotState.reservedBytes_3_16b = Array.Empty<byte>();
        idx += 16;

        dobotState.vRobot = BitConverter.ToDouble(msg, idx);
        idx += sizeof(double);

        dobotState.iRobot = BitConverter.ToDouble(msg, idx);
        idx += sizeof(double);

        dobotState.programState = BitConverter.ToDouble(msg, idx);
        idx += sizeof(double);

        dobotState.safetyIOIn = new byte[2];
        dobotState.safetyIOIn[0] = msg[idx];
        idx++;
        dobotState.safetyIOIn[1] = msg[idx];
        idx++;

        dobotState.safetyIOOut = new byte[2];
        dobotState.safetyIOOut[0] = msg[idx];
        idx++;
        dobotState.safetyIOOut[1] = msg[idx];
        idx++;

        dobotState.reservedBytes_4_76b = Array.Empty<byte>();
        idx += 76;

        dobotState.qTarget = new double[6];
        for (int i = 0; i < dobotState.qTarget.Length; i++)
        {
            dobotState.qTarget[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.qDTarget = new double[6];
        for (int i = 0; i < dobotState.qDTarget.Length; i++)
        {
            dobotState.qDTarget[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.qDDTarget = new double[6];
        for (int i = 0; i < dobotState.qDDTarget.Length; i++)
        {
            dobotState.qDDTarget[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.iTarget = new double[6];
        for (int i = 0; i < dobotState.iTarget.Length; i++)
        {
            dobotState.iTarget[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.mTarget = new double[6];
        for (int i = 0; i < dobotState.mTarget.Length; i++)
        {
            dobotState.mTarget[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.qActual = new double[6];
        for (int i = 0; i < dobotState.qActual.Length; i++)
        {
            dobotState.qActual[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.qDActual = new double[6];
        for (int i = 0; i < dobotState.qDActual.Length; i++)
        {
            dobotState.qDActual[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.iActual = new double[6];
        for (int i = 0; i < dobotState.iActual.Length; i++)
        {
            dobotState.iActual[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.actualTCPForce = new double[6];
        for (int i = 0; i < dobotState.actualTCPForce.Length; i++)
        {
            dobotState.actualTCPForce[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.toolVectorActual = new double[6];
        for (int i = 0; i < dobotState.toolVectorActual.Length; i++)
        {
            dobotState.toolVectorActual[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.tCPSpeedActual = new double[6];
        for (int i = 0; i < dobotState.tCPSpeedActual.Length; i++)
        {
            dobotState.tCPSpeedActual[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.tCPForce = new double[6];
        for (int i = 0; i < dobotState.tCPForce.Length; i++)
        {
            dobotState.tCPForce[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.toolVectorTarget = new double[6];
        for (int i = 0; i < dobotState.toolVectorTarget.Length; i++)
        {
            dobotState.toolVectorTarget[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.tCPSpeedTarget = new double[6];
        for (int i = 0; i < dobotState.tCPSpeedTarget.Length; i++)
        {
            dobotState.tCPSpeedTarget[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.motorTemperatures = new double[6];
        for (int i = 0; i < dobotState.motorTemperatures.Length; i++)
        {
            dobotState.motorTemperatures[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.jointModes = new double[6];
        for (int i = 0; i < dobotState.jointModes.Length; i++)
        {
            dobotState.jointModes[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.vActual = new double[6];
        for (int i = 0; i < dobotState.vActual.Length; i++)
        {
            dobotState.vActual[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.handType = new byte[4];
        dobotState.handType[0] = msg[idx];
        idx++;
        dobotState.handType[1] = msg[idx];
        idx++;
        dobotState.handType[2] = msg[idx];
        idx++;
        dobotState.handType[3] = msg[idx];
        idx++;

        dobotState.user = msg[idx];
        idx++;

        dobotState.tool = msg[idx];
        idx++;

        dobotState.runQueuedCmd = msg[idx];
        idx++;

        dobotState.pauseCmdFlag = msg[idx];
        idx++;

        dobotState.velocityRatio = msg[idx];
        idx++;

        dobotState.accelerationRatio = msg[idx];
        idx++;

        dobotState.reservedBytes_5_1b = 0;
        idx++;

        dobotState.xYZVelocityRatio = msg[idx];
        idx++;

        dobotState.rVelocityRatio = msg[idx];
        idx++;

        dobotState.xYZAccelerationRatio = msg[idx];
        idx++;

        dobotState.rAccelerationRatio = msg[idx];
        idx++;

        dobotState.reservedBytes_6_2b = Array.Empty<byte>();
        idx += 2;

        dobotState.brakeStatus = msg[idx];
        idx++;

        dobotState.enableStatus = msg[idx];
        idx++;

        dobotState.dragStatus = msg[idx];
        idx++;

        dobotState.runningStatus = msg[idx];
        idx++;

        dobotState.errorStatus = msg[idx];
        idx++;

        dobotState.jogStatusCR = msg[idx];
        idx++;

        dobotState.cRRobotType = msg[idx];
        idx++;

        dobotState.dragButtonSignal = msg[idx];
        idx++;

        dobotState.enableButtonSignal = msg[idx];
        idx++;

        dobotState.recordButtonSignal = msg[idx];
        idx++;

        dobotState.reappearButtonSignal = msg[idx];
        idx++;

        dobotState.jawButtonSignal = msg[idx];
        idx++;

        dobotState.sixForceOnline = msg[idx];
        idx++;

        dobotState.collisionState = msg[idx];
        idx++;

        dobotState.armApproachState = msg[idx];
        idx++;

        dobotState.j4ApproachState = msg[idx];
        idx++;

        dobotState.j5ApproachState = msg[idx];
        idx++;

        dobotState.j6ApproachState = msg[idx];
        idx++;

        dobotState.reservedBytes_7_61b = Array.Empty<byte>();
        idx += 61;

        dobotState.vibrationDisZ = BitConverter.ToDouble(msg, idx);
        idx += sizeof(double);

        dobotState.currentCommandId = BitConverter.ToUInt64(msg, idx);
        idx += sizeof(ulong);

        dobotState.mActual = new double[6];
        for (int i = 0; i < dobotState.mActual.Length; i++)
        {
            dobotState.mActual[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.load = BitConverter.ToDouble(msg, idx);
        idx += sizeof(double);

        dobotState.centerX = BitConverter.ToDouble(msg, idx);
        idx += sizeof(double);

        dobotState.centerY = BitConverter.ToDouble(msg, idx);
        idx += sizeof(double);

        dobotState.centerZ = BitConverter.ToDouble(msg, idx);
        idx += sizeof(double);

        dobotState.userCoordinates = new double[6];
        for (int i = 0; i < dobotState.userCoordinates.Length; i++)
        {
            dobotState.userCoordinates[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.toolCoordinates = new double[6];
        for (int i = 0; i < dobotState.toolCoordinates.Length; i++)
        {
            dobotState.toolCoordinates[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.reservedBytes_8_8b = Array.Empty<byte>();
        idx += 8;

        dobotState.sixForceValue = new double[6];
        for (int i = 0; i < dobotState.sixForceValue.Length; i++)
        {
            dobotState.sixForceValue[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.targetQuaternion = new double[4];
        for (int i = 0; i < dobotState.targetQuaternion.Length; i++)
        {
            dobotState.targetQuaternion[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.actualQuaternion = new double[4];
        for (int i = 0; i < dobotState.actualQuaternion.Length; i++)
        {
            dobotState.actualQuaternion[i] = BitConverter.ToDouble(msg, idx);
            idx += sizeof(double);
        }

        dobotState.autoManualMode = msg[idx];
        idx++;

        dobotState.exportStatus = BitConverter.ToUInt16(msg, idx);
        idx += sizeof(ushort);

        dobotState.safetyState = msg[idx];
        idx++;

        dobotState.safetyStateNA = msg[idx];
        //idx++;

        dobotState.reservedBytes_9_18b = Array.Empty<byte>();
        //idx += 18;

        return dobotState;
    }
}

