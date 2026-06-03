using System.Threading.Tasks;
using TruOS.Shared;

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