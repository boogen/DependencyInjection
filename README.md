# Unity Lightweight Dependency Injection (DI) Framework

A minimal, fast, and reflection-based **Dependency Injection container** built for Unity.  
Supports **constructor injection**, **field/property injection**, **singleton/transient lifetimes**, and **hierarchical scopes** for scene-based dependency management.

---

## 🚀 Features

- 🔧 **Constructor, field, and property injection** via `[Inject]` attribute  
- 🧩 **Hierarchical scopes** – each scene or prefab can have its own `DiContainer`  
- ♻️ **Automatic disposal** of `IDisposable` singletons  
- 🏗️ **Build-up injection** for existing `MonoBehaviour` instances  
- ⚡ **Fast reflection caching and no external dependencies**  
- 🪶 Works great in **Unity Editor and runtime builds**

---

## 📁 Structure Overview

| File / Class | Purpose |
|---------------|----------|
| **`DiContainer`** | Core dependency container, handles registration, resolution, and lifetime management. |
| **`InjectAttribute`** | Marks fields, properties, or constructors for dependency injection. |
| **`BindingKey`** | Internal struct for identifying bindings (type + optional ID). |
| **`Binding`** | Internal binding configuration (lifetime, factory, instance). |
| **`ServiceLifetime`** | Enum for `Singleton` or `Transient` services. |
| **`SceneContext`** | Unity `MonoBehaviour` responsible for creating and managing a scene-level DI scope. |
| **`IGameInstaller`** | Interface used to define installer scripts that register bindings for a scene or feature. |

---

## 🧠 Usage Example

### 1. Create an Installer

```csharp
using DependencyInjection;
using UnityEngine;

public class GameInstaller : MonoBehaviour, IGameInstaller
{
    public void Install(DiContainer container)
    {
        container.Register<IPlayerService, PlayerService>();
        container.RegisterInstance(new GameConfig("v1.0"));
    }
}
```

### 2. Inject Dependencies

```csharp
using DependencyInjection;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Inject] private IPlayerService _playerService;
    [Inject(optional: true)] private GameConfig _config;

    void Start()
    {
        _playerService.Init();
        Debug.Log($"Running game version: {_config?.Version}");
    }
}
```

### 3. Scene Context Setup

Attach `SceneContext` and your `GameInstaller` to an empty GameObject in the scene:

```
Scene
 ├── SceneContext (MonoBehaviour)
 └── GameInstaller (implements IGameInstaller)
```

At runtime:
- `SceneContext` creates a root `DiContainer`
- All `IGameInstaller`s are executed to register dependencies
- Every `MonoBehaviour` in the scene is automatically injected

---

## 🧩 Lifetimes

| Lifetime | Description |
|-----------|--------------|
| **Singleton** | One instance per scope (shared unless overridden by child scope) |
| **Transient** | A new instance is created each time it’s resolved |

---

## 🔒 Circular Dependency Detection

The container detects and throws an error for circular references like:

```csharp
class A { public A(B b) { } }
class B { public B(A a) { } }
```

This prevents runtime recursion and ensures clean architecture.

---

## 🧹 Disposal

When a `DiContainer` is disposed (for example, when a `SceneContext` is destroyed), all `IDisposable` singletons created in that scope are automatically disposed in reverse order of creation.

---

## 🧩 Example of Scoped Containers

```csharp
void Awake()
{
    var root = new DiContainer();
    root.RegisterInstance(new GlobalConfig());

    var levelScope = root.CreateChildScope();
    levelScope.Register<IEnemySpawner, EnemySpawner>();
}
```

Child scopes can override parent bindings and access parent singletons.

---

## 🧰 Unity Integration

- Works in `RuntimeInitializeOnLoadMethod` (`BeforeSceneLoad`)
- Uses `FindObjectsByType` to inject dependencies into all `MonoBehaviour`s in the scene
- Compatible with **Addressables**, **additive scenes**, and **prefab-based installers**

---

## 📜 License

MIT License © 2025 — feel free to use and modify.
