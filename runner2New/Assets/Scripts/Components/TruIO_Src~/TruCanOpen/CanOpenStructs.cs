using System;
using System.Collections;
using System.Collections.Generic;

namespace TruCanOpen
{
    public enum OperationalMode
    {
        AutoSetup = -2,
        TactDirectionMode = -1,
        NoModeChange_Or_NoModeAssigned = 0,
        Homing = 6,
        ProfilePosition = 1,
        ProfileVelocity = 3
    }

    public enum MotionProfileType
    {
        TrapezoidalRamp = 0,
        RampWithLimitedJerk = 3
    }

    // There are 51 homing methods.
    // See ReferencingNotes.txt for some details and section 6.5.2 (Referenzfahrt-Methode [Referencing-Method]) in
    // the manual (page 82 in the German manual) for some more details (especially pictures).
    public enum HomingMethod
    {
        NegLimitSwitch_NegDir_ImpulseR = 1,
        PosLimitSwitch_PosDir_ImpulseL = 2,
        ReferenceSwitch_LeftSide_PosDir_ImpulseL = 3,
        ReferenceSwitch_LeftSide_PosDir_ImpulseR = 4,
        ReferenceSwitch_RightSide_NegDir_ImpulseL = 5,
        ReferenceSwitch_RightSide_NegDir_ImpulseR = 6,
        ReferenceSwitch_LeftSide_PosDir_LimitReverse_ImpulseL = 7,
        ReferenceSwitch_LeftSide_PosDir_LimitReverse_ImpulseR = 8,
        ReferenceSwitch_RightSide_PosDir_LimitReverse_ImpulseL = 9,
        ReferenceSwitch_RightSide_PosDir_LimitReverse_ImpulseR = 10,
        ReferenceSwitch_RightSide_NegDir_LimitReverse_ImpulseR = 11,
        ReferenceSwitch_RightSide_NegDir_LimitReverse_ImpulseL = 12,
        ReferenceSwitch_LeftSide_NegDir_LimitReverse_ImpulseR = 13,
        ReferenceSwitch_LeftSide_NegDir_LimitReverse_ImpulseL = 14,
        NegLimitSwitch_NegDir = 17,
        PosLimitSwitch_PosDir = 18,
        ReferenceSwitch_LeftSide_PosDir_RightApproach = 19,
        ReferenceSwitch_LeftSide_PosDir_LeftApproach = 20,
        ReferenceSwitch_RightSide_NegDir_LeftApproach = 21,
        ReferenceSwitch_RightSide_NegDir_RightApproach = 22,
        ReferenceSwitch_LeftSide_PosDir_RightApproach_LimitReverse = 23,
        ReferenceSwitch_LeftSide_PosDir_LeftApproach_LimitReverse = 24,
        ReferenceSwitch_RightSide_PosDir_RightApproach_LimitReverse = 25,
        ReferenceSwitch_RightSide_PosDir_LeftApproach_LimitReverse = 26,
        ReferenceSwitch_RightSide_NegDir_LeftApproach_LimitReverse = 27,
        ReferenceSwitch_RightSide_NegDir_RightApproach_LimitReverse = 28,
        ReferenceSwitch_LeftSide_NegDir_LeftApproach_LimitReverse = 29,
        ReferenceSwitch_LeftSide_NegDir_RightApproach_LimitReverse = 30,
        CurrentPosition_ImpulseL = 33,
        CurrentPosition_ImpulseR = 34,
        CurrentPosition = 35,
        Block_NegDir_ImpulseR = -1,
        Block_PosDir_ImpulseL = -2,
        ReferenceSwitch_LeftSide_PosDir_ImpulseL_BlockReverse = -7,
        ReferenceSwitch_LeftSide_PosDir_ImpulseR_BlockReverse = -8,
        ReferenceSwitch_RightSide_PosDir_ImpulseL_BlockReverse = -9,
        ReferenceSwitch_RightSide_PosDir_ImpulseR_BlockReverse = -10,
        ReferenceSwitch_RightSide_NegDir_ImpulseR_BlockReverse = -11,
        ReferenceSwitch_RightSide_NegDir_ImpulseL_BlockReverse = -12,
        ReferenceSwitch_LeftSide_NegDir_ImpulseR_BlockReverse = -13,
        ReferenceSwitch_LeftSide_NegDir_ImpulseL_BlockReverse = -14,
        Block_NegDir = -17,
        Block_PosDir = -18,
        ReferenceSwitch_LeftSide_PosDir_RightApproach_BlockReverse = -23,
        ReferenceSwitch_LeftSide_PosDir_LeftApproach_BlockReverse = -24,
        ReferenceSwitch_RightSide_PosDir_RightApproach_BlockReverse = -25,
        ReferenceSwitch_RightSide_PosDir_LeftApproach_BlockReverse = -26,
        ReferenceSwitch_RightSide_NegDir_LeftApproach_BlockReverse = -27,
        ReferenceSwitch_RightSide_NegDir_RightApproach_BlockReverse = -28,
        ReferenceSwitch_LeftSide_NegDir_LeftApproach_BlockReverse = -29,
        ReferenceSwitch_LeftSide_NegDir_RightApproach_BlockReverse = -30
    }

    public readonly struct Statusword
    {
        // RTSO (Ready To Switch On)
        public readonly bool readyToSwitchOn;

        // SO (Switched On)
        public readonly bool switchedOn;

        // OE (Operation Enabled)
        public readonly bool operationEnabled;

        // FAULT (see 1003h)
        public readonly bool fault;

        // VE (Voltage Enabled)
        public readonly bool voltageEnabled;

        // QS (Quick Stop)
        // Note that QS' bit is flipped: control is in Quick Stop if bit is 0.
        // (Which is why this variable gets a negation in its name)
        public readonly bool notQuickStop;

        // SOD (Switched On Disabled)
        public readonly bool switchedOnDisabled;

        // WARN (Warning)
        public readonly bool warning;

        // SYNC (Synchronisation)
        // If true, control is synchronized with bus.
        public readonly bool synchronisation;

        // REM (Remote)
        // Should always be true (unless a "special movement mode" is active, whatever that means)
        public readonly bool remote;

        // TARG
        public readonly bool target;

        // ILA (Internal Limit Active)
        public readonly bool internalLimitActive;

        // OMS (Operation Mode Specific)
        // There are two of these
        public readonly bool operationModeSpecificBit12;
        public readonly bool operationModeSpecificBit13;

        // Bit 14 is unused
        public readonly bool bit14;

        // CLA (Closed Loop Active)
        // Is true when Closed Loop is enabled and control has the status Operation Enabled
        public readonly bool closedLoopActive;

        public static Statusword FromBytes(byte[] statusBytes)
        {
            if (statusBytes.Length != 2)
            {
                throw new ArgumentException($"Invalid number of bytes for Statusword. Expected 2 got {statusBytes.Length}.");
            }

            BitArray statusBits = new BitArray(statusBytes);

            return new Statusword(
                readyToSwitchOn: statusBits[0],
                switchedOn: statusBits[1],
                operationEnabled: statusBits[2],
                fault: statusBits[3],
                voltageEnabled: statusBits[4],
                notQuickStop: statusBits[5],
                switchedOnDisabled: statusBits[6],
                warning: statusBits[7],
                synchronisation: statusBits[8],
                remote: statusBits[9],
                target: statusBits[10],
                internalLimitActive: statusBits[11],
                operationModeSpecificBit12: statusBits[12],
                operationModeSpecificBit13: statusBits[13],
                bit14: statusBits[14],
                closedLoopActive: statusBits[15]
            );
        }

        private Statusword(bool readyToSwitchOn, bool switchedOn, bool operationEnabled,
            bool fault, bool voltageEnabled, bool notQuickStop,
            bool switchedOnDisabled, bool warning, bool synchronisation,
            bool remote, bool target, bool internalLimitActive,
            bool operationModeSpecificBit12, bool operationModeSpecificBit13, bool bit14,
            bool closedLoopActive)
        {
            this.readyToSwitchOn = readyToSwitchOn;
            this.switchedOn = switchedOn;
            this.operationEnabled = operationEnabled;
            this.fault = fault;
            this.voltageEnabled = voltageEnabled;
            this.notQuickStop = notQuickStop;
            this.switchedOnDisabled = switchedOnDisabled;
            this.warning = warning;
            this.synchronisation = synchronisation;
            this.remote = remote;
            this.target = target;
            this.internalLimitActive = internalLimitActive;
            this.operationModeSpecificBit12 = operationModeSpecificBit12;
            this.operationModeSpecificBit13 = operationModeSpecificBit13;
            this.bit14 = bit14;
            this.closedLoopActive = closedLoopActive;
        }

        public override string ToString()
        {
            return $"" +
                $"Statusword:" + "\n" +
                $"Ready To Switch On: {readyToSwitchOn}" + "\n" +
                $"Switched On: {switchedOn}" + "\n" +
                $"Operation Enabled: {operationEnabled}" + "\n" +
                $"Fault: {fault}" + "\n" +
                $"Voltage Enabled: {voltageEnabled}" + "\n" +
                $"Not Quick Stop: {notQuickStop}" + "\n" +
                $"Switched On Disabled: {switchedOnDisabled}" + "\n" +
                $"Warning: {warning}" + "\n" +
                $"Synchronisation: {synchronisation}" + "\n" +
                $"Remote: {remote}" + "\n" +
                $"Target: {target}" + "\n" +
                $"Internal Limit Active: {internalLimitActive}" + "\n" +
                $"Operation Mode Specific Bit12: {operationModeSpecificBit12}" + "\n" +
                $"Operation Mode Specific Bit13: {operationModeSpecificBit13}" + "\n" +
                $"Bit14 (unused): {bit14}" + "\n" +
                $"Closed Loop Active: {closedLoopActive}" +
                $"";
        }
    }

    public struct Controlword
    {
        // SO(Switched On)
        public bool switchedOn;

        // EV(Enable Voltage)
        public bool enableVoltage;

        // QS(Quick Stop)
        // Note that QS' bit is flipped: control will go to Quick Stop if bit is 0.
        // (Which is why this variable gets a negation in its name)
        public bool notQuickStop;

        // EO(Enable Operation)
        public bool enableOperation;

        // OMS(Operation Mode Specific)
        // There are three of these here, and a fourth one later
        public bool operationModeSpecificBit4;
        public bool operationModeSpecificBit5;
        public bool operationModeSpecificBit6;

        // FR(Fault Reset)
        public bool faultReset;

        // HALT
        // Will cause a stop in the following modes of operation:
        //   - Profile Position
        //   - Velocity
        //   - Profile Velocity
        //   - Profile Torque
        //   - Interpolated Position Mode
        public bool halt;

        // OMS(Operation Mode Specific)
        //Bedeutung abhängig vom gewählten Betriebsmodus
        public bool operationModeSpecificBit9;

        public byte[] ToBytes()
        {
            byte[] bytes = new byte[2];

            BitArray bits = new BitArray(new byte[] { 0, 0 });

            bits[0] = switchedOn;
            bits[1] = enableVoltage;
            bits[2] = notQuickStop;
            bits[3] = enableOperation;
            bits[4] = operationModeSpecificBit4;
            bits[5] = operationModeSpecificBit5;
            bits[6] = operationModeSpecificBit6;
            bits[7] = faultReset;
            bits[8] = halt;
            bits[9] = operationModeSpecificBit9;

            bits.CopyTo(bytes, 0);
            Array.Reverse(bytes);

            return bytes;
        }
    }

    public struct Polarity
    {
        // Bit 6: VEL(Velocity)
        // If true, reverses the spin direction in the following modes:
        //  - Profile Velocity Mode
        //  - Cyclic Synchronous Velocity Mode

        // Bit 7: POS(Position)
        // If true, reverses the spin direction in the following modes:
        //  - Profile Position Mode
        //  - Cyclic Synchronous Position Mode

        public bool profileVelocityReversed;
        public bool profilePositionReversed;

        public byte[] ToBytes()
        {
            byte[] bytes = new byte[1];

            BitArray bits = new BitArray(new byte[] { 0 });

            bits[6] = profileVelocityReversed;
            bits[7] = profilePositionReversed;

            bits.CopyTo(bytes, 0);

            return bytes;
        }

        public static Polarity FromBytes(byte[] polarityByte)
        {
            if (polarityByte.Length != 1)
            {
                throw new ArgumentException($"Invalid number of bytes for Polarity. Expected 1 got {polarityByte.Length}.");
            }

            BitArray polarityBits = new BitArray(polarityByte);

            return new Polarity()
            {
                profileVelocityReversed = polarityBits[6],
                profilePositionReversed = polarityBits[7]
            };
        }

        public override string ToString()
        {
            return $"Profile Velocity: {(profileVelocityReversed ? "Reversed" : "Regular")} direction" +
                $" -- Profile Position: {(profilePositionReversed ? "Reversed" : "Regular")} direction" +
                $"";
        }
    }
}