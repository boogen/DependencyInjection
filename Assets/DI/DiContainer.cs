using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace DependencyInjection
{
    public class DiContainer : IDisposable
    {
        private readonly Dictionary<BindingKey, Binding> _bindings = new();
        private readonly List<IDisposable> _disposables = new();
        private readonly HashSet<Type> _resolutionStack = new();
        private bool _disposed = false;

        public DiContainer Parent { get; }
        public DiContainer(DiContainer parent = null) => Parent = parent;

        // Registration API
        public DiContainer Register<TService, TImpl>(ServiceLifetime lifetime = ServiceLifetime.Singleton, string id = null) where TImpl : TService
        {
            return Register(typeof(TService), lifetime, id, c => c.Create(typeof(TImpl)));
        }

        public DiContainer RegisterInstance<TService>(TService instance, string id = null)
        {
            var key = new BindingKey(typeof(TService), id);
            _bindings[key] = new Binding
            {
                Lifetime = ServiceLifetime.Singleton,
                Factory = _ => instance,
                SingletonInstance = instance
            };
            if (instance is IDisposable d) _disposables.Add(d);
            return this;
        }

        public DiContainer Register(Type serviceType, ServiceLifetime lifetime, string id, Func<DiContainer, object> factory)
        {
            var key = new BindingKey(serviceType, id);
            _bindings[key] = new Binding { Lifetime = lifetime, Factory = factory };
            return this;
        }

        public DiContainer CreateChildScope() => new DiContainer(this);

        public T Resolve<T>(string id = null) => (T)Resolve(typeof(T), id);

        public bool TryResolve<T>(out T service, string id = null)
        {
            var ok = TryResolve(typeof(T), id, out var obj);
            service = ok ? (T)obj : default;
            return ok;
        }

        public object Resolve(Type type, string id = null)
        {
            if (TryResolve(type, id, out var obj)) return obj;
            throw new InvalidOperationException($"No binding found for {type.Name}{(id == null ? "" : $"#{id}")}.");
        }

        // Resolve
        private bool TryResolve(Type type, string id, out object obj)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(DiContainer));
            obj = null;

            if (type.IsValueType || type == typeof(string))
            {
                var bound = TryResolveBound(type, id, out obj);
                return bound;
            }

            if (TryResolveBound(type, id, out obj)) return true;

            if (!type.IsAbstract && !type.IsInterface)
            {
                obj = Create(type);
                return true;
            }

            return false;
        }

        private bool TryResolveBound(Type type, string id, out object obj)
        {
            obj = null;

            for (var scope = this; scope != null; scope = scope.Parent)
            {
                var key = new BindingKey(type, id);
                if (!scope._bindings.TryGetValue(key, out var b)) continue;

                if (b.Lifetime == ServiceLifetime.Singleton)
                {
                    if (b.SingletonInstance == null)
                    {
                        b.SingletonInstance = b.Factory(scope);
                        if (b.SingletonInstance is IDisposable d) scope._disposables.Add(d);
                    }
                    obj = b.SingletonInstance;
                }
                else
                {
                    obj = b.Factory(scope);
                }
                return true;
            }

            return false;
        }

        // Build/inject an existing object (MonoBehaviour, ScriptableObject, etc.)
        public void BuildUp(object instance)
        {
            if (instance == null) return;

            var type = instance.GetType();
            foreach (var field in GetInjectableFields(type))
            {
                var (id, optional) = ReadInjectInfo(field);
                if (TryResolve(field.FieldType, id, out var dep))
                {
                    field.SetValue(instance, dep);
                }
                else if (!optional)
                {
                    throw new InvalidOperationException($"[Inject] field {type.Name}.{field.Name} not found: {field.FieldType.Name}{(id == null ? "" : $"#{id}")}");
                }
            }

            foreach (var prop in GetInjectableProps(type))
            {
                var (id, optional) = ReadInjectInfo(prop);
                if (TryResolve(prop.PropertyType, id, out var dep))
                {
                    prop.SetValue(instance, dep);
                }
                else if (!optional)
                {
                    throw new InvalidOperationException($"[Inject] property {type.Name}.{prop.Name} not found: {prop.PropertyType.Name}{(id == null ? "" : $"#{id}")}");
                }
            }
        }

        // Object factory via constructor injection
        internal object Create(Type implType)
        {
            if (_resolutionStack.Contains(implType))
                throw new InvalidOperationException($"[Inject] Circular dependency detected: {implType.Name} -> {string.Join(" -> ", _resolutionStack.Select(t => t.Name))}");

            _resolutionStack.Add(implType);
            try
            {
                var ctor = ChooseConstructor(implType);
                var parameters = ctor.GetParameters();
                var args = new object[parameters.Length];
                for (int i = 0; i < parameters.Length; ++i)
                {
                    var p = parameters[i];
                    var inject = p.GetCustomAttribute<InjectAttribute>();
                    var id = inject?.Id;
                    var optional = inject?.Optional == true;

                    if (TryResolve(p.ParameterType, id, out var dep)) args[i] = dep;
                    else if (optional) args[i] = GetDefault(p.ParameterType);
                    else throw new InvalidOperationException($"[Inject] Cannot resolve {implType.Name} ctor param {p.Name}: {p.ParameterType.Name}{(id == null ? "" : $"#{id}")}");
                }

                var obj = ctor.Invoke(args);
                BuildUp(obj);
                return obj;
            }
            finally
            {
                _resolutionStack.Remove(implType);
            }

        }

        private static ConstructorInfo ChooseConstructor(Type t)
        {
            var ctors = t.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
            if (ctors.Length == 0) throw new InvalidOperationException($"{t.Name} has no public constructors.");

            var marked = ctors.FirstOrDefault(c => c.GetCustomAttribute<InjectAttribute>() != null);
            return marked ?? ctors.OrderByDescending(c => c.GetParameters().Length).First();
        }

        private static IEnumerable<FieldInfo> GetInjectableFields(Type t) =>
            t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(f => f.GetCustomAttribute<InjectAttribute>() != null);

        private static IEnumerable<PropertyInfo> GetInjectableProps(Type t) =>
            t.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
             .Where(p => p.CanWrite && p.GetCustomAttribute<InjectAttribute>() != null);

        private static (string id, bool optional) ReadInjectInfo(MemberInfo mi)
        {
            var a = mi.GetCustomAttribute<InjectAttribute>();
            return (a?.Id, a?.Optional ?? false);
        }

        private static object GetDefault(Type t) => t.IsValueType ? Activator.CreateInstance(t) : null;


        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            // Dispose singletons created in this scope (not parents)
            for (int i = _disposables.Count - 1; i >= 0; i--)
            {
                try { _disposables[i]?.Dispose(); } catch { /* swallow */ }
            }
            _disposables.Clear();
            _bindings.Clear();

        }
    }
}

