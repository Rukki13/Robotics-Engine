using Dryve.Lowlevel;
using UnityEngine;

namespace Dryve
{
    public partial class DryveController
    {
        public class ManualMoveRequest : GoToPositionRequest
        {
            public ManualMoveRequest(DryveController dryve, float velocity, float acceleration, float deceleration) : base(dryve, velocity > 0 ? dryve.settings.minMaxPosition.x : dryve.settings.minMaxPosition.y, Mathf.Min(Mathf.Abs(velocity), dryve.settings.positioningMaxVelocity), acceleration, deceleration)
            {
                handle = new ManualMoveRequestHandle(velocity);
            }

            public override void Execute(DryveController dryve)
            {
                dryve.absolutePositioningState = AbsolutPositioningState.None;
                base.Execute(dryve);
                if (handle.Aborted)
                {
                    return;
                }

                ManualMoveRequestHandle _handle = (handle as ManualMoveRequestHandle);

                if (_handle.velocityUpdated)
                {
                    _handle.velocityUpdated = false;
                    velocity = Mathf.Min(Mathf.Abs(_handle.velocity), dryve.settings.positioningMaxVelocity);

                    dryve.dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.InstantNewParameterAdoption);
                    dryve.dryveLowLevel.Set(Commands.profileVelocity, velocity);
                    dryve.dryveLowLevel.Set(Commands.targetPosition, _handle.velocity > 0 ? dryve.settings.minMaxPosition.x : dryve.settings.minMaxPosition.y);
                    dryve.dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.StartInstantNewParameterAdoption);
                    dryve.dryveLowLevel.Set(Commands.ControlWord, (ControllWord)StateCommand.EnableOperation);
                }

                handle.success = false;
                handle.isDone = false;
                handle.progress = 0;
            }
        }
    }
}