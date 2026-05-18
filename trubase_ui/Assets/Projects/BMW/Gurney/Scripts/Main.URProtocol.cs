using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;

namespace TruOS.Projects.BMW.Gurney
{
    public partial class Main
    {
        private const int REGISTER_COMMAND = 6;
        private const int REGISTER_STATE = 6;
        private const int REGISTER_POSITION = 5;

        private const int REGISTER_LOWERPOS_X = 0;
        private const int REGISTER_LOWERPOS_Y = 1;
        private const int REGISTER_LOWERPOS_Z = 2;
        private const int REGISTER_LOWERPOS_RX = 3;
        private const int REGISTER_LOWERPOS_RY = 4;
        private const int REGISTER_LOWERPOS_RZ = 5;
        private const int REGISTER_HOVERPOS_X = 6;
        private const int REGISTER_HOVERPOS_Y = 7;
        private const int REGISTER_HOVERPOS_Z = 8;
        private const int REGISTER_HOVERPOS_RX = 9;
        private const int REGISTER_HOVERPOS_RY = 10;
        private const int REGISTER_HOVERPOS_RZ = 11;

        private const int CMD_FLUSH = -1;
        private const int CMD_GO_TO_SEARCH = 0;
        private const int CMD_GO_TO_PARK = 1;
        private const int CMD_HANDLE_ITEMS_12 = 12;
        private const int CMD_HANDLE_ITEM_3 = 3;
        private const int CMD_HANDLE_ITEM_4 = 4;

        private const int STATE_IDLE = -1;
        private const int STATE_DONE = -2;
        private const int STATE_HANDLING_ITEMS_12 = 12;
        private const int STATE_HANDLING_ITEM_3 = 3;
        private const int STATE_HANDLING_ITEM_4 = 4;

        private const int POS_SEARCH = 0;
        private const int POS_PARK = 1;

        private int ReadState() => _urDriver.ReadOutputIntRegister(REGISTER_STATE);
        private int ReadPosition() => _urDriver.ReadOutputIntRegister(REGISTER_POSITION);

        private void WriteCommand(int command)
        {
            _urDriver.WriteIntRegister(REGISTER_COMMAND, command);
            _logger.Log($"Command sent: {command}");
        }

        private void WriteHoverPosRegisters(double x, double y, double z, double rx, double ry, double rz)
        {
            _urDriver.WriteDoubleRegister(REGISTER_HOVERPOS_X, x);
            _urDriver.WriteDoubleRegister(REGISTER_HOVERPOS_Y, y);
            _urDriver.WriteDoubleRegister(REGISTER_HOVERPOS_Z, z);
            _urDriver.WriteDoubleRegister(REGISTER_HOVERPOS_RX, rx);
            _urDriver.WriteDoubleRegister(REGISTER_HOVERPOS_RY, ry);
            _urDriver.WriteDoubleRegister(REGISTER_HOVERPOS_RZ, rz);
        }

        private void WriteLowerPosRegisters(double x, double y, double z, double rx, double ry, double rz)
        {
            _urDriver.WriteDoubleRegister(REGISTER_LOWERPOS_X, x);
            _urDriver.WriteDoubleRegister(REGISTER_LOWERPOS_Y, y);
            _urDriver.WriteDoubleRegister(REGISTER_LOWERPOS_Z, z);
            _urDriver.WriteDoubleRegister(REGISTER_LOWERPOS_RX, rx);
            _urDriver.WriteDoubleRegister(REGISTER_LOWERPOS_RY, ry);
            _urDriver.WriteDoubleRegister(REGISTER_LOWERPOS_RZ, rz);
        }

        private async UniTask WaitForState(int expectedState, CancellationToken ct)
        {
            while (ReadState() != expectedState)
            {
                ct.ThrowIfCancellationRequested();
                await Task.Delay(50, cancellationToken: ct);
            }
            _logger.Log($"State reached: {expectedState}");
        }

        private async UniTask EnsureIdle(CancellationToken ct)
        {
            int state = ReadState();
            if (state == STATE_IDLE)
                return;

            if (state != STATE_DONE)
                await WaitForState(STATE_DONE, ct);

            WriteCommand(CMD_FLUSH);
            await WaitForState(STATE_IDLE, ct);
        }

        private async UniTask SendCommand(int command, CancellationToken ct)
        {
            await EnsureIdle(ct);
            WriteCommand(command);
        }
    }
}
