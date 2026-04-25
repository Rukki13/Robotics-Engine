namespace TruOS.TrubaseUI.Features.AppRouters
{
    public enum GuardResultType
    {
        Allow,
        Block,
        Redirect
    }

    /// <summary>
    /// Result returned by a guard. Can Allow, Block (with typed reason), or Redirect.
    /// </summary>
    public readonly struct GuardResult
    {
        public GuardResultType Type { get; }
        public object BlockReason { get; }
        public Route RedirectTarget { get; }
        public object RedirectPayload { get; }

        private GuardResult(GuardResultType type, object blockReason, Route redirectTarget, object redirectPayload)
        {
            Type = type;
            BlockReason = blockReason;
            RedirectTarget = redirectTarget;
            RedirectPayload = redirectPayload;
        }

        public static GuardResult Allow => new(GuardResultType.Allow, null, null, null);

        public static GuardResult Block(object reason = null) =>
            new(GuardResultType.Block, reason, null, null);

        public static GuardResult Redirect(Route target) =>
            new(GuardResultType.Redirect, null, target, null);

        public static GuardResult Redirect<TPayload>(Route<TPayload> target, TPayload payload)
            where TPayload : struct, IRoutePayload =>
            new(GuardResultType.Redirect, null, target, payload);

        public bool IsAllow => Type == GuardResultType.Allow;
        public bool IsBlock => Type == GuardResultType.Block;
        public bool IsRedirect => Type == GuardResultType.Redirect;
    }
}
