namespace TruOS.TrubaseUI.Features.AppRouters
{
    /// <summary>
    /// Context provided when a navigation is blocked by a guard.
    /// Contains the intended destination and the block reason for UI handling.
    /// </summary>
    public class NavigationBlockContext
    {
        /// <summary>The route that was blocked.</summary>
        public Route IntendedRoute { get; }

        /// <summary>The payloads that were intended for the navigation.</summary>
        public object IntendedPayload { get; }

        /// <summary>The typed block reason from the guard.</summary>
        public object Reason { get; }

        public NavigationBlockContext(Route intendedRoute, object intendedPayload, object reason)
        {
            IntendedRoute = intendedRoute;
            IntendedPayload = intendedPayload;
            Reason = reason;
        }
    }
}
