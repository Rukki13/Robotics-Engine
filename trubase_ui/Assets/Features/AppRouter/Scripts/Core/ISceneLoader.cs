using System.Threading;
using Cysharp.Threading.Tasks;

namespace TruOS.TrubaseUI.Features.AppRouters
{
    /// <summary>
    /// Interface for scene loading. Plug in your own scene management implementation.
    /// The routing system never calls this directly — SceneLoadMiddleware does.
    /// </summary>
    public interface ISceneLoader
    {
        /// <summary>The name of the currently active scene.</summary>
        string ActiveScene { get; }

        /// <summary>Loads the specified scene. Must respect cancellation.</summary>
        UniTask LoadScene(string sceneName, CancellationToken ct);
    }
}
