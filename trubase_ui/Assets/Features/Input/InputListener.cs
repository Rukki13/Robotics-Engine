using System;
using System.Collections.Generic;

namespace TruOS.Features.Input
{
    public class InputListener
    {
        private readonly Dictionary<AppInput, List<Action>> _subscriptions = new();

        public IEnumerable<AppInput> RegisteredInputs => _subscriptions.Keys;

        public InputListener() { }

        public InputListener(params (AppInput input, Action callback)[] subscriptions)
        {
            foreach (var (input, callback) in subscriptions)
                Subscribe(input, callback);
        }

        public void Subscribe(AppInput input, Action callback)
        {
            if (!_subscriptions.TryGetValue(input, out var list))
            {
                list = new List<Action>();
                _subscriptions[input] = list;
            }
            list.Add(callback);
        }

        public void Unsubscribe(AppInput input, Action callback)
        {
            if (!_subscriptions.TryGetValue(input, out var list))
                return;

            list.Remove(callback);

            if (list.Count == 0)
                _subscriptions.Remove(input);
        }

        public void UnsubscribeAll() => _subscriptions.Clear();

        public void Invoke(AppInput input)
        {
            if (!_subscriptions.TryGetValue(input, out var list))
                return;

            for (int i = 0; i < list.Count; i++)
                list[i].Invoke();
        }
    }
}
