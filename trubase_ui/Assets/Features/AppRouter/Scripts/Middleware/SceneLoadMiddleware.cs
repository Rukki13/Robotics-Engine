using System.Threading;
using Cysharp.Threading.Tasks;
using TruOS.Shared.Utilities.Logging;

namespace TruOS.TrubaseUI.Features.AppRouters
{
    /// <summary>
    /// Middleware that loads scenes based on route metadata.
    /// Routes declare their scene via .WithMetadata("scene", "SceneName").
    /// Requires an ISceneLoader implementation.
    /// </summary>
    public class SceneLoadMiddleware : IRouteMiddleware
    {
        #region Private Fields

        private readonly ISceneLoader _sceneLoader;

        #endregion

        #region Public Properties

        /// <inheritdoc/>
        public int Order => 0;

        #endregion

        #region Public Methods

        public SceneLoadMiddleware(ISceneLoader sceneLoader)
        {
            _sceneLoader = sceneLoader;
        }

        /// <inheritdoc/>
        public async UniTask<MiddlewareResult> Process(NavigationContext context, CancellationToken ct)
        {
            var targetScene = context.TargetRoute.GetMetadata<string>("scene");
            if (targetScene == null || targetScene == _sceneLoader.ActiveScene)
                return MiddlewareResult.Continue;

            MyLogger<SceneLoadMiddleware>.StaticLog($"Loading scene '{targetScene}' for route {context.TargetRoute.FullPath}.");
            await _sceneLoader.LoadScene(targetScene, ct);
            return MiddlewareResult.Continue;
        }

        #endregion
    }
}
