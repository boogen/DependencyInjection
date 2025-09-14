using System;

namespace DependencyInjection 
{
    public readonly struct BindingKey : IEquatable<BindingKey>
    {
        public readonly Type ServiceType;
        public readonly string Id;

        public BindingKey(Type serviceType, string id)
        {
            ServiceType = serviceType;
            Id = id;
        }

        public bool Equals(BindingKey other) => ServiceType == other.ServiceType && Id == other.Id;
        public override bool Equals(object obj) => obj is BindingKey k && Equals(k);
        public override int GetHashCode() => (ServiceType?.GetHashCode() ?? 0) * 486187739 ^ (Id?.GetHashCode() ?? 0);
        public override string ToString() => $"{ServiceType?.Name}{(Id == null ? "" : $"#{Id}")}";
    }
}
