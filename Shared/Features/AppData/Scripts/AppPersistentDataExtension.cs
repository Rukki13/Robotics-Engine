using Cysharp.Threading.Tasks;
using MyProject.Utilities.Logging;
using UnityEngine;

namespace TruOS.Shared.Features.AppData
{
    /// <summary>
    /// Base class for AppPersistentData extensions.
    /// Each extension is a singleton MonoBehaviour that self-initializes on Awake.
    ///
    /// Lifecycle:
    ///   Awake → SetStaticReference() → OnInitialize() (async) → IsInitialized = true
    ///   OnDestroy → OnCleanup() (async) → ClearStaticReference()
    ///
    /// Callers:
    ///   Normal code: AppPersistentData.project.DoSomething() — direct, synchronous.
    ///   Early-boot code: await AppPersistentData.project.AwaitInitAsync(); then call normally.
    /// </summary>
    public abstract class AppPersistentDataExtension<T> : MonoBehaviour where T : AppPersistentDataExtension<T>
    {
        public bool IsInitialized { get; private set; }
        [SerializeField] protected MyLogger<T> _logger;

        private UniTask _initTask;

        private void Awake()
        {
            _logger.TryInit();
            SetStaticReference();
            _initTask = InitializeInternalAsync();
        }

        private async UniTask InitializeInternalAsync()
        {
            await OnInitializeAsync();
            IsInitialized = true;
        }

        private void OnDestroy()
        {
            IsInitialized = false;
            OnCleanup();
            ClearStaticReference();
        }

        /// <summary>
        /// Await this to guarantee the extension is initialized before proceeding.
        /// Usage: await AppPersistentData.project.AwaitInitAsync();
        /// </summary>
        public UniTask AwaitInitAsync()
        {
            return IsInitialized ? UniTask.CompletedTask : _initTask;
        }

        /// <summary>
        /// Assert guard for synchronous methods. Stripped in release builds.
        /// </summary>
        [System.Diagnostics.Conditional("UNITY_ASSERTIONS")]
        protected void AssertInitialized()
        {
            _logger.Assert(IsInitialized, "Used before initialization completed.");
        }

        /// <summary>
        /// Set AppPersistentData.xxx = this. Called in Awake before init starts.
        /// </summary>
        protected abstract void SetStaticReference();

        /// <summary>
        /// Clear AppPersistentData.xxx = null. Called in OnDestroy after cleanup.
        /// </summary>
        protected abstract void ClearStaticReference();

        /// <summary>
        /// Async initialization logic.
        /// </summary>
        protected abstract UniTask OnInitializeAsync();

        /// <summary>
        /// Async cleanup logic.
        /// </summary>
        protected abstract void OnCleanup();
    }
}
