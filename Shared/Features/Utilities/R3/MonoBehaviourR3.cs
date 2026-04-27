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
            if (!_isInitialized)
            {
                Initialize();
                _isInitialized = true;
            }
        }

        protected virtual void OnEnable()
        {
            if (!_isInitialized)
            {
                Initialize();
                _isInitialized = true;
            }
        }

        protected virtual void OnDestroy()
        {
            _disposables.Dispose();
        }
        #endregion

        #region Protected Methods
        protected abstract void Initialize();
        protected void Subscribe<T>(Observable<T> observable, Action<T> onNext)
        {
            observable.Subscribe(onNext).AddTo(ref _disposables);
        }
        #endregion
    }
}