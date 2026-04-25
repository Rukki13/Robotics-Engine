using System.Threading;
using Cysharp.Threading.Tasks;

namespace TruOS.TrubaseUI.Features.AppRouters
{
    /// <summary>
    /// Base screen interface. Screens without a payload implement this directly.
    /// </summary>
    public interface IScreen
    {
        /// <summary>Called when the screen's route is entered.</summary>
        UniTask OnScreenEnter(CancellationToken ct);

        /// <summary>
        /// Called when the screen's route is exited.
        /// <param name="isInitialHide">True when called on registration to hide the screen
        /// before any navigation has occurred. Screens should skip cleanup logic but still hide.</param>
        /// </summary>
        UniTask OnScreenExit(CancellationToken ct, bool isInitialHide = false);

        /// <summary>
        /// Called instead of OnScreenEnter when returning via Pop().
        /// Default: falls back to OnScreenEnter.
        /// </summary>
        UniTask OnScreenResume(CancellationToken ct) => OnScreenEnter(ct);

        /// <summary>
        /// Receives a boxed payload from the router before OnScreenEnter.
        /// Default: does nothing (for screens without payloads).
        /// IScreen&lt;T&gt; provides the implementation automatically.
        /// </summary>
        void ReceivePayload(object payload) { }
    }

    /// <summary>
    /// Screen interface with a typed payload. The router sets Payload before calling OnScreenEnter.
    /// </summary>
    public interface IScreen<T> : IScreen where T : struct, IRoutePayload
    {
        /// <summary>The route payload, auto-set by the router before OnScreenEnter.</summary>
        T Payload { get; set; }

        /// <inheritdoc/>
        void IScreen.ReceivePayload(object payload) => Payload = (T)payload;
    }
}
