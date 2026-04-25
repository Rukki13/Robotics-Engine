using System.Collections.Generic;

namespace TruOS.TrubaseUI.Features.AppRouters
{
    /// <summary>
    /// Context passed through the navigation pipeline (guards and middleware).
    /// Contains information about the current and target routes and their payloads.
    /// </summary>
    public class NavigationContext
    {
        /// <summary>The route being navigated to (leaf of the target chain).</summary>
        public Route TargetRoute { get; }

        /// <summary>The full target chain from root to leaf.</summary>
        public IReadOnlyList<Route> TargetChain { get; }

        /// <summary>The currently active route (leaf), or null if no route is active.</summary>
        public Route CurrentRoute { get; }

        /// <summary>The currently active chain, or empty if no route is active.</summary>
        public IReadOnlyList<Route> CurrentChain { get; }

        /// <summary>Payloads for each route in the target chain, keyed by route full path.</summary>
        internal Dictionary<string, object> Payloads { get; }

        public NavigationContext(
            Route targetRoute,
            IReadOnlyList<Route> targetChain,
            Route currentRoute,
            IReadOnlyList<Route> currentChain,
            Dictionary<string, object> payloads)
        {
            TargetRoute = targetRoute;
            TargetChain = targetChain;
            CurrentRoute = currentRoute;
            CurrentChain = currentChain;
            Payloads = payloads;
        }

        /// <summary>
        /// Gets the payload for a specific route in the target chain.
        /// </summary>
        public TPayload GetPayload<TPayload>(Route<TPayload> route) where TPayload : struct, IRoutePayload
        {
            if (Payloads.TryGetValue(route.FullPath, out var payload) && payload is TPayload typed)
                return typed;
            return default;
        }
    }
}
