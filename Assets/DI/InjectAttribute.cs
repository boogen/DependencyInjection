using System;

namespace DependencyInjection
{
    [AttributeUsage(AttributeTargets.Constructor | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class InjectAttribute : Attribute
    {
        public string Id { get; }
        public bool Optional { get; }

        public InjectAttribute(string id = null, bool optional = false)
        {
            Id = id;
            Optional = optional;
        }
    }
}
