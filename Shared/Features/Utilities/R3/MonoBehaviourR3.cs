using System;
using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;
using UnityEngine.Events;

namespace TruOS.Shared.Features.Utilities.R3
{
    public abstract class MonoBehaviourR3 : MonoBehaviour
    {
        protected bool _isInitialized;
        protected DisposableBag _disposables;

        #region Unity Lifecycle
        protected virtual void Awake()
        {
            EnsureInitialized();
        }

        protected virtual void OnEnable()
        {
            EnsureInitialized();
        }

        protected virtual void OnDestroy()
        {
            _disposables.Dispose();
        }
        #endregion

        #region Protected Methods
        protected abstract void Initialize();
        protected void EnsureInitialized()
        {
            if (!_isInitialized)
            {
                Initialize();
                _isInitialized = true;
            }
        }
        protected void Subscribe<T>(Observable<T> observable, Action<T> onNext)
        {
            observable.Subscribe(onNext).AddTo(ref _disposables);
        }
        #endregion
    }
}