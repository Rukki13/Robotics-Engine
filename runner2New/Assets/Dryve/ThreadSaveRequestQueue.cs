using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dryve
{
    [Serializable]
    public class ThreadSaveRequestQueue
    {
        [SerializeField]
        private List<Request> requestQueue = new();//Using list because Queue<> is not visible in inspector
        private readonly object requestQueueLock = new();

        public void Enqueue(Request request)
        {
            lock (requestQueueLock)
            {
                requestQueue.Add(request);
            }
        }

        public void EnqueueFront(Request request)
        {
            lock (requestQueueLock)
            {
                if (requestQueue.Count > 0)
                {
                    requestQueue[0].started = false;
                }
                requestQueue.Insert(0, request);
            }
        }

        public bool TryPeek(out Request request)
        {
            lock (requestQueueLock)
            {
                if (requestQueue.Count > 0)
                {
                    request = requestQueue[0];
                    return true;
                }
                request = null;
                return false;
            }
        }

        public bool TryDequeue(out Request request)
        {
            lock (requestQueueLock)
            {
                if (requestQueue.Count > 0)
                {
                    request = requestQueue[0];
                    requestQueue.RemoveAt(0);
                    return true;
                }
                request = null;
                return false;
            }
        }

        public Request Dequeue()
        {
            lock (requestQueueLock)
            {
                Request request = requestQueue[0];
                requestQueue.RemoveAt(0);
                return request;
            }
        }

        public void Clear()
        {
            lock (requestQueueLock)
            {
                requestQueue.Clear();
            }
        }

        public void AbortAll()
        {
            lock (requestQueueLock)
            {
                for (int i = 0; i < requestQueue.Count; i++)
                {
                    requestQueue[i].handle.Abort();
                }
            }
        }
    }
}