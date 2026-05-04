using System.Threading;
using Cysharp.Threading.Tasks;
using TruOS.TrubaseUI.Features.AppRouters;

namespace TruOS.TrubaseUI.Features.UI.Map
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