using System;

namespace DependencyInjection
{
    internal sealed class Binding
    {
        public ServiceLifetime Lifetime;
        public Func<DiContainer, object> Factory;
        public object SingletonInstance;
    }
}