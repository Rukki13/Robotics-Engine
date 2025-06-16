using System;
using Dryve.Lowlevel;
using UnityEngine;

namespace Dryve
{    public partial class DryveControl
    {
        [Serializable]
        public class GoToPositionRequest : Request
        {
            public float targetPosition;

            public float velocity;
            public float acceleration;
            public float deceleration;

            public float startingPosition;

            public GoToPositionRequest(DryveControl dryve, float targetPosition, float velocity, float acceleration, float deceleration) : base()
            {
                handle = new RequestHandle();
                this.velocity = Mathf.Max(0, velocity);
                this.acceleration = Mathf.Clamp(acceleration, 0, dryve.settings.maxAcceleration);
                this.deceleration = Mathf.Clamp(deceleration, 0, dryve.settings.maxAcceleration);
                this.targetPosition = Mathf.Clamp(targetPosition, dryve.settings.minMaxPosition.x, dryve.settings.minMaxPosition.y);

                Debug.Log($"{targetPosition} {velocity} {acceleration} {deceleration} {startingPosition}");
            }

            public override void Execute(DryveControl dryve)
            {
                //Abort stuff
                if (handle.Aborted)
                {
                    if (started)
                    {
                        dryve.ExecuteStateCommand(StateCommand.Halt);
                    }
                    handle.success = false;
                    handle.isDone = true;
                    return;
                }

                if (started)
                {
                    //Update prograss and flag handle done if target reached
                    if (dryve.absolutePositioningState.HasFlag(AbsolutPositioningState.TargetReached))
                    {
                        dryve.ExecuteStateCommand(StateCommand.Halt);
                        
                        handle.success = true;
                        handle.isDone = true;
                        handle.progress = 1;
                    }
                    else
                    {
                        handle.progress = Mathf.Clamp01(Mathf.Abs((dryve.currentPosition - startingPosition) / (targetPosition - startingPosition)));
                    }
                }
                else
                {
                    //Halt current operation to ensure execution
                    dryve.ExecuteStateCommand(StateCommand.Halt);

                    startingPosition = dryve.dryveLowLevel.Get(Commands.positionActualValue);

                    dryve.ChangeMode(Mode.ProfilePosition);

                    dryve.dryveLowLevel.Set(Commands.profileVelocity, velocity);
                    dryve.dryveLowLevel.Set(Commands.profileAcceleration, acceleration);
                    dryve.dryveLowLevel.Set(Commands.profileDeceleration, deceleration);

                    dryve.dryveLowLevel.Set(Commands.targetPosition, targetPosition);


                    dryve.dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.EnableOperation);
                    dryve.dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.Start);
                    dryve.UpdateStatus();
                    if (dryve.absolutePositioningState.HasFlag(AbsolutPositioningState.TargetReached) || !dryve.absolutePositioningState.HasFlag(AbsolutPositioningState.NewSetpoint))
                    {
                        Debug.Log("Here has problem, dryve.absolutePositioningState.HasFlag(AbsolutPositioningState.TargetReached): "
                            + dryve.absolutePositioningState.HasFlag(AbsolutPositioningState.TargetReached)
                            + "dryve.absolutePositioningState.HasFlag(AbsolutPositioningState.NewSetpoint): " + dryve.absolutePositioningState.HasFlag(AbsolutPositioningState.NewSetpoint));
                    }
                    dryve.dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.EnableOperation);

                    started = true;
                }
            }
        }

        [Serializable]
        public class GoToRelativeRequest : Request {
            public float targetPosition;

            public float velocity;
            public float acceleration;
            public float deceleration;

            public float startingPosition;

            public GoToRelativeRequest(DryveControl dryve, float targetPosition, float velocity, float acceleration, float deceleration) : base() {
                handle = new RequestHandle();
                this.velocity = Mathf.Max(0, velocity);
                this.acceleration = Mathf.Clamp(acceleration, 0, dryve.settings.maxAcceleration);
                this.deceleration = Mathf.Clamp(deceleration, 0, dryve.settings.maxAcceleration);
                this.targetPosition = targetPosition;

                Debug.Log($"{targetPosition} {velocity} {acceleration} {deceleration} {startingPosition}");
            }

            public override void Execute(DryveControl dryve) {
                //Abort stuff
                if (handle.Aborted) {
                    if (started) {
                        dryve.ExecuteStateCommand(StateCommand.Halt);
                    }
                    handle.success = false;
                    handle.isDone = true;
                    return;
                }

                if (started) {
                    //Update prograss and flag handle done if target reached
                    if (dryve.absolutePositioningState.HasFlag(AbsolutPositioningState.TargetReached)) {
                        dryve.ExecuteStateCommand(StateCommand.Halt);

                        handle.success = true;
                        handle.isDone = true;
                        handle.progress = 1;
                    } else {
                        handle.progress = Mathf.Clamp01(Mathf.Abs((dryve.currentPosition - startingPosition) / (targetPosition - startingPosition)));
                    }
                } else {
                    //Halt current operation to ensure execution
                    dryve.ExecuteStateCommand(StateCommand.Halt);

                    startingPosition = dryve.dryveLowLevel.Get(Commands.positionActualValue);

                    dryve.ChangeMode(Mode.ProfilePosition);

                    dryve.dryveLowLevel.Set(Commands.profileVelocity, velocity);
                    dryve.dryveLowLevel.Set(Commands.profileAcceleration, acceleration);
                    dryve.dryveLowLevel.Set(Commands.profileDeceleration, deceleration);

                    dryve.dryveLowLevel.Set(Commands.targetPosition, targetPosition);


                    dryve.dryveLowLevel.Set(Commands.ControlWord, (ControllWord)((int)StateCommand.EnableOperation | (int)ControllWord.ModeSpecific_C));
                    dryve.dryveLowLevel.Set(Commands.ControlWord, (ControllWord)((int)StateCommand.Start | (int)ControllWord.ModeSpecific_C));
                    dryve.UpdateStatus();
                    if (dryve.absolutePositioningState.HasFlag(AbsolutPositioningState.TargetReached) || !dryve.absolutePositioningState.HasFlag(AbsolutPositioningState.NewSetpoint)) {
                        Debug.Log("Here has problem, dryve.absolutePositioningState.HasFlag(AbsolutPositioningState.TargetReached): "
                            + dryve.absolutePositioningState.HasFlag(AbsolutPositioningState.TargetReached)
                            + "dryve.absolutePositioningState.HasFlag(AbsolutPositioningState.NewSetpoint): " + dryve.absolutePositioningState.HasFlag(AbsolutPositioningState.NewSetpoint));
                    }
                    dryve.dryveLowLevel.Set(Commands.ControlWord, (ControllWord)((int)StateCommand.EnableOperation | (int)ControllWord.ModeSpecific_C));

                    started = true;
                }
            }
        }
    }
}