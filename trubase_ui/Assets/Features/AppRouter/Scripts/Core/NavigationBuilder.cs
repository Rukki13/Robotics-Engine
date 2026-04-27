using System;
using System.Collections.Generic;
using TruOS.Shared.Utilities.Logging;

namespace TruOS.TrubaseUI.Features.AppRouters
{
    /// <summary>
    /// Fluent builder for navigations. Always ends with .Execute().
    /// Created by AppRouter.Push() and AppRouter.Replace().
    /// </summary>
    public class NavigationBuilder
    {
        #region Private Fields

        private readonly Route _target;
        private readonly Dictionary<string, object> _payloads = new();
        private readonly Action<Route, Dictionary<string, object>> _executeCallback;
        private bool _executed;

        #endregion

        #region Public Methods

        internal NavigationBuilder(Route target, Action<Route, Dictionary<string, object>> executeCallback)
        {
            _target = target;
            _executeCallback = executeCallback;
        }

        /// <summary>
        /// Adds a payload for a specific route in the hierarchy.
        /// </summary>
        public NavigationBuilder With<TPayload>(Route<TPayload> route, TPayload payload)
            where TPayload : struct, IRoutePayload
        {
            _payloads[route.FullPath] = payload;
            return this;
        }

        /// <summary>
        /// Executes the navigation with all provided payloads.
        /// </summary>
        public void Execute()
        {
            if (_executed)
            {
                MyLogger<NavigationBuilder>.StaticLogWarning("Execute() called multiple times on the same builder. Ignoring.");
                return;
            }
            _executed = true;
            _executeCallback(_target, _payloads);
        }

        #endregion
    }
}
