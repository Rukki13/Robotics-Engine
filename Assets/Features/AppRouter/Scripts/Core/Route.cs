using System;
using System.Collections.Generic;

namespace TruOS.Features.AppRouters
{
    /// <summary>
    /// Non-generic route base. Holds segment, parent chain, metadata, and computed full path.
    /// Routes with a payload type use Route&lt;T&gt; instead.
    /// </summary>
    public class Route
    {
        #region Public Properties
        /// <summary>The local segment name (e.g. "detail").</summary>
        public string Segment { get; }

        /// <summary>The parent route, or null if this is a root route.</summary>
        public Route Parent { get; }

        /// <summary>The full path computed from the parent chain (e.g. "/missions/detail").</summary>
        public string FullPath { get; }

        /// <summary>Whether this route expects a typed payload.</summary>
        public virtual bool HasPayloadType => false;

        /// <summary>The payload System.Type, or null for no-payload routes.</summary>
        public virtual Type PayloadType => null;
        #endregion

        #region Private Fields
        private readonly Dictionary<string, object> _metadata = new();
        #endregion

        #region Public Methods
        public Route(string segment, Route parent = null)
        {
            if (string.IsNullOrWhiteSpace(segment))
                throw new ArgumentException("Route segment cannot be null or empty.", nameof(segment));

            Segment = segment;
            Parent = parent;
            FullPath = parent != null ? $"{parent.FullPath}/{segment}" : $"/{segment}";
        }

        /// <summary>Adds a metadata key-value pair to this route. Returns self for chaining.</summary>
        public Route WithMetadata(string key, object value)
        {
            _metadata[key] = value;
            return this;
        }

        /// <summary>Gets a metadata value by key, or default if not found.</summary>
        public T GetMetadata<T>(string key)
        {
            if (_metadata.TryGetValue(key, out var value) && value is T typed)
                return typed;
            return default;
        }

        /// <summary>Checks if a metadata key exists on this route.</summary>
        public bool HasMetadata(string key) => _metadata.ContainsKey(key);

        /// <summary>Returns the full ancestor chain from root to this route (inclusive).</summary>
        public List<Route> GetChain()
        {
            var chain = new List<Route>();
            var current = this;
            while (current != null)
            {
                chain.Add(current);
                current = current.Parent;
            }
            chain.Reverse();
            return chain;
        }

        /// <summary>
        /// Returns true if 'target' is this route or any ancestor
        /// </summary>
        /// <returns>Returns True if 'target' is this route or any ancestor</returns>
        public bool IsChildOf(Route target)
        {
            var current = this;
            while (current != null)
            {
                if (current == target) return true;
                current = current.Parent;
            }
            return false;
        }

        public override string ToString() => FullPath;
        #endregion
    }

    /// <summary>
    /// A route with a typed payload contract.
    /// </summary>
    public class Route<TPayload> : Route where TPayload : struct, IRoutePayload
    {
        /// <inheritdoc/>
        public override bool HasPayloadType => true;

        /// <inheritdoc/>
        public override Type PayloadType => typeof(TPayload);

        public Route(string segment, Route parent = null) : base(segment, parent) { }

        /// <summary>Adds a metadata key-value pair. Returns self for chaining.</summary>
        public new Route<TPayload> WithMetadata(string key, object value)
        {
            base.WithMetadata(key, value);
            return this;
        }
    }
}
