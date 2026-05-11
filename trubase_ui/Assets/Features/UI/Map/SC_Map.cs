using System.Threading;
using Cysharp.Threading.Tasks;
using TruOS.Features.AppRouters;

namespace TruOS.Features.UI.Map
{
    public class SC_Map : IScreen
    {
        public UniTask OnScreenEnter(CancellationToken ct)
        {
            return UniTask.CompletedTask;
        }

        public UniTask OnScreenExit(CancellationToken ct, bool isInitialHide = false)
        {
            return UniTask.CompletedTask;
        }
    }
}