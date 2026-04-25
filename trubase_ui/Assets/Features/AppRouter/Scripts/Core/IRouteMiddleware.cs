using System.Threading;
using Cysharp.Threading.Tasks;

namespace TruOS.TrubaseUI.Features.AppRouters
{
    public enum MiddlewareResult
    {
        Continue,
        Block
    }

    /// <summary>
    /// Middleware that runs between guard evaluation and subscriber notification.
    /// </summary>
    public interface IRouteMiddleware
    {
        /// <summary>Execution priority. Lower values run first.</summary>
        int Order { get; }

        /// <summary>
        /// Processes the navigation. Return Continue to proceed or Block to abort.
        /// Must respect the cancellation token.
        /// </summary>
        UniTask<MiddlewareResult> Process(NavigationContext context, CancellationToken ct);
    }
}
