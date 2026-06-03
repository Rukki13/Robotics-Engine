using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using TruOS.Features;
using TruOS.Features.Utilities.Logging;
using UnityEngine;

namespace TruOS.Features.AppData
{
    public class LogicalDescriptors : RobotBehaviour
    {
        [ExportFunction("Wait")]
        public async Task Wait(int delay)
        {
            await Task.Delay(delay);
        }
    }
}