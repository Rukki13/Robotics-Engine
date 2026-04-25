using System.Collections.Generic;

namespace TruOS.TrubaseUI.Features.AppRouters
{
    /// <summary>
    /// Context passed to transition hooks during navigation.
    /// Contains all routes that are exiting and entering, along with their payloads.
    /// Extensions (screens, animations, etc.) use this to orchestrate transitions.
    /// </summary>
    public class RouteTransitionContext
    {
        /// <summary>Routes leaving the active chain, ordered leaf-to-root.</summary>
        public IReadOnlyList<Route> Exiting { get; }

        /// <summary>Routes entering the active chain, ordered root-to-leaf. Each entry includes its payload.</summary>
        public IReadOnlyList<RouteEntry> Entering { get; }

        /// <summary>Whether this transition was triggered by a Pop (back navigation).</summary>
        public bool IsPop { get; }

        public RouteTransitionContext(IReadOnlyList<Route> exiting, IReadOnlyList<RouteEntry> entering, bool isPop)
        {
            Exiting = exiting;
            Entering = entering;
            IsPop = isPop;
        }

        /// <summary>
        /// A route entering the active chain, with its payload and hierarchy depth.
        /// </summary>
        public readonly struct RouteEntry
        {
            public Route Route { get; }
            public object Payload { get; }
            public int Depth { get; }

            public RouteEntry(Route route, object payload, int depth)
            {
                Route = route;
                Payload = payload;
                Depth = depth;
            }
        }
    }
}
