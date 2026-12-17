using System;
using System.Collections.Generic;

namespace HelloDev.Bootstrap
{
    /// <summary>Typed services owned by one bootstrap run.</summary>
    public sealed class BootstrapContext
    {
        private readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

        public void Register<T>(T service) where T : class
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            Type contract = typeof(T);
            if (_services.TryGetValue(contract, out object current) && !ReferenceEquals(current, service))
                throw new InvalidOperationException($"A service for {contract.FullName} is already registered.");
            _services[contract] = service;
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
            if (TryGet<T>(out T service)) return service;
            throw new InvalidOperationException($"No service registered for {typeof(T).FullName}.");
        }

        public bool Unregister<T>(T service) where T : class
        {
            if (_services.TryGetValue(typeof(T), out object current) && ReferenceEquals(current, service))
                return _services.Remove(typeof(T));
            return false;
        }
    }
}
