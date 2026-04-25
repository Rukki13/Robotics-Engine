using System;

namespace TruOS.TrubaseUI.Features.AppRouters
{
    /// <summary>
    /// Handler for route events without payload access.
    /// </summary>
    public class RouteHandler
    {
        /// <summary>Called when the route is entered.</summary>
        public Action OnEnter { get; set; }

        /// <summary>Called when the route is exited.</summary>
        public Action OnExit { get; set; }
    }

    /// <summary>
    /// Handler for route events with typed payload and hierarchy depth.
    /// </summary>
    public class RouteHandler<TPayload> where TPayload : struct, IRoutePayload
    {
        /// <summary>
        /// Called when the route is entered.
        /// Receives the typed payload and hierarchy depth (0 = leaf, 1 = parent, etc.).
        /// </summary>
        public Action<TPayload, int> OnEnter { get; set; }

        /// <summary>Called when the route is exited.</summary>
        public Action OnExit { get; set; }
    }
}
