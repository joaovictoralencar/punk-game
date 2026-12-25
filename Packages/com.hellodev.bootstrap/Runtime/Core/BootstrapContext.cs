using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace HelloDev.Bootstrap
{
    /// <summary>Typed services owned by one bootstrap run.</summary>
    public partial class BootstrapContext
    {
        private readonly Dictionary<Type, object> _services = new();
        private readonly Dictionary<Type, List<UniTaskCompletionSource<object>>> _waiters = new();

        [AutoStaticsCleanup]
        public static BootstrapContext Global { get; private set; } = new BootstrapContext();

        [OnExitingPlayMode]
        public static void ResetGlobal()
        {
            Global?.ClearWaiters();
            Global = new BootstrapContext();
        }
        
        public void Register<T>(T service) where T : class
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            Type contract = typeof(T);
            if (_services.TryGetValue(contract, out object current) && !ReferenceEquals(current, service))
                throw new InvalidOperationException($"A service for {contract.FullName} is already registered.");

            _services[contract] = service;

            if (_waiters.Remove(contract, out List<UniTaskCompletionSource<object>> list))
            {
                foreach (var tcs in list)
                    tcs.TrySetResult(service);
            }
        }

        public bool TryGet<T>(out T service) where T : class
        {
            if (_services.TryGetValue(typeof(T), out object value))
            {
                service = (T)value;
                return true;
            }

            service = null;
            return false;
        }

        public T Get<T>() where T : class
        {
            if (TryGet(out T service)) return service;
            throw new InvalidOperationException($"No service registered for {typeof(T).FullName}.");
        }

        public bool Unregister<T>(T service) where T : class
        {
            if (_services.TryGetValue(typeof(T), out object current) && ReferenceEquals(current, service))
                return _services.Remove(typeof(T));
            return false;
        }

        public async UniTask<T> WaitForAsync<T>(CancellationToken cancellationToken = default) where T : class
        {
            if (TryGet<T>(out T existing))
                return existing;

            cancellationToken.ThrowIfCancellationRequested();

            Type contract = typeof(T);
            var utcs = new UniTaskCompletionSource<object>();

            if (!_waiters.TryGetValue(contract, out List<UniTaskCompletionSource<object>> list))
            {
                list = new List<UniTaskCompletionSource<object>>();
                _waiters[contract] = list;
            }

            list.Add(utcs);

            await using (cancellationToken.Register(() =>
                         {
                             if (_waiters.TryGetValue(contract, out List<UniTaskCompletionSource<object>> waiters))
                             {
                                 waiters.Remove(utcs);
                                 if (waiters.Count == 0)
                                     _waiters.Remove(contract);
                             }

                             utcs.TrySetCanceled(cancellationToken);
                         }))
            {
                return (T)await utcs.Task;
            }
        }

        /// <summary>Cancels and removes all pending WaitForAsync subscriptions.</summary>
        public void ClearWaiters()
        {
            // Snapshot and clear first, because continuations may add new waiters
            var pending = new List<List<UniTaskCompletionSource<object>>>(_waiters.Values);
            _waiters.Clear();

            foreach (var list in pending)
            foreach (var tcs in list)
                tcs.TrySetCanceled();
        }
    }
}