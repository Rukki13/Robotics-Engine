using System;
using UnityEngine;
using UnityEngine.Events;

namespace TruOS.Features.UI.Program
{
    public abstract class WC_InputSource : MonoBehaviour
    {
        public UnityAction<object> OnValueChanged;
        private bool _isInitialized = false;
        
        protected abstract void Initialize();
        protected  void EnsureInitialized()
        {
            if (!_isInitialized)
            {
                Initialize();
                _isInitialized = true;
            }
        }

        public object GetValue()
        {
            EnsureInitialized();
            return GetValueInternal();
        }

        public void SetValue(object value)
        {
            EnsureInitialized();
            SetValueInternal(value);
        }

        public void Reset()
        {
            EnsureInitialized();
            ResetInternal();
        }

        protected abstract void ResetInternal();
        protected abstract object GetValueInternal();
        protected abstract void SetValueInternal(object value);
    }
}