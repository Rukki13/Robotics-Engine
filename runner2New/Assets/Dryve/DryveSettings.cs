using System;
using System.Collections.Generic;
using Dryve.Lowlevel;
using UnityEngine;

namespace Dryve
{
    [Serializable]
    public class DryveSettings
    {
        [Header("Connection")]
        public bool autoConnect = false;
        public string ip = "";
        public int port = 502;

        [Header("General")]
        public DryveController.SettingAction generalSettingAction;

        public SIUnit_Exponent siUnitExponent = SIUnit_Exponent.m0_000_01;

        public float feedConstantFeed = 0.025f;
        public uint feedConstantShaftRevolutions = 1;
        public Vector2Int gearRatio = new(1, 1);
        public Vector2 minMaxPosition = new(0, 0);
        public float maxAcceleration = 0.1f;
        public List<ErrorCode> autoFaultResetErrors = new() { ErrorCode.LoadSupplyLow };

        [Header("Homing")]
        public float homingVelocity = 0.01f;
        public float homingAcceleration = 0.01f;
        public HomingMethod homingMethod = HomingMethod.LimitSwitchNegative;
        public float homingOffset = 0;
        public bool forceHoming;

        [Header("Absolut Positioning")]
        public float positioningVelocity = 0.05f;
        public float positioningAccelleration = 0.1f;
        public float positioningDeceleration = 0.1f;
        public float positioningMaxVelocity = 0.1f;
    }
}