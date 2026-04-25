using System;

namespace TruOS.TrubaseUI.Features.AppRouters
{
    /// <summary>
    /// Marks a reference-type payload field as optional.
    /// Fields without this attribute are considered required and must not be null.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class OptionalAttribute : Attribute { }
}
