using System;

namespace TruOS.TrubaseUI.Features.AppRouters
{
    /// <summary>
    /// Marks a static class as a source of Route definitions.
    /// Used by the editor to discover routes for the RouteRef inspector dropdown.
    /// Has no runtime behavior.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class RouteProviderAttribute : Attribute { }
}
