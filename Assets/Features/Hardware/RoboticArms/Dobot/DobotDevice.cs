using UnityEngine;
using TruOS.Shared;   // ExportFunction / ExportParameter attributes

namespace TruOS.Features.Hardware.RoboticArms
{
    /// <summary>
    /// Dobot arm device. Inherits the generic arm [ExportFunction]s from <see cref="ArmDevice"/>
    /// (Linear Move, Joint Move, Play Program, Reset) and adds Dobot-specific actions, each of
    /// which forwards to the <see cref="DobotDriver"/>. Adds no Update() of its own so the base
    /// ArmDevice jog loop keeps running.
    /// </summary>
    public class DobotDevice : ArmDevice
    {
        private DobotDriver DobotDriver => Driver as DobotDriver;

        [ExportFunction("Enable Robot")]
        public void EnableRobot() => DobotDriver?.EnableRobot();

        [ExportFunction("Disable Robot")]
        public void DisableRobot() => DobotDriver?.DisableRobot();

        [ExportFunction("Power On")]
        public void PowerOn() => DobotDriver?.PowerOn();

        [ExportFunction("Program Pause")]
        public void ProgramPause() => DobotDriver?.PauseProgram();

        [ExportFunction("Program Continue")]
        public void ProgramContinue() => DobotDriver?.ContinueProgram();

        [ExportFunction("Program Stop")]
        public void ProgramStop() => DobotDriver?.StopProgram();

        [ExportFunction("Stop Motion")]
        public void StopMotion() => DobotDriver?.StopMotion();

        [ExportFunction("Reset Errors")]
        public void ResetErrors() => DobotDriver?.ClearError();

        [ExportFunction("Emergency Stop")]
        public void EmergencyStop() => DobotDriver?.EmergencyStop();

        [ExportFunction("Set Freedrive")]
        public void SetFreedrive([ExportParameter("Enabled")] bool enabled) => DobotDriver?.SetFreedrive(enabled);

        [ExportFunction("Set Speed Factor")]
        public void SetSpeedFactor([ExportParameter("Percent")] float percent) => DobotDriver?.SetSpeedFactor(percent);

        [ExportFunction("Set Digital Output")]
        public void SetDigitalOutput([ExportParameter("Index")] int index, [ExportParameter("On")] bool on)
            => DobotDriver?.SetDigitalOutput(index, on);

        // Box-pick hooks: forwarded to a BoxPickController placed on a child (or this) object.
        [ExportFunction("Box Pick / Dry Run")]
        public void BoxPickDryRun() => GetComponentInChildren<IBoxPickRunner>()?.DryRun();

        [ExportFunction("Box Pick / Execute")]
        public void BoxPickExecute() => GetComponentInChildren<IBoxPickRunner>()?.Execute();
    }

    /// <summary>Implemented by the box-pick orchestrator so the device can trigger it from the UI.</summary>
    public interface IBoxPickRunner
    {
        void DryRun();
        void Execute();
    }
}
