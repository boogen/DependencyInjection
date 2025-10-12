using DependencyInjection;
using UnityEngine;

public sealed class SceneContext : MonoBehaviour
{
    public static DiContainer Root { get; private set; }
    public DiContainer Container { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void EnsureRoot()
    {
        if (Root == null) Root = new DiContainer();
    }

    void Awake()
    {
        if (Root == null) Root = new DiContainer();
        Container = Root.CreateChildScope();

        foreach (var installer in GetComponentsInChildren<IGameInstaller>(true))
            installer.Install(Container);

        var monos = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
        foreach (var mb in monos)
        {
            Container.BuildUp(mb);
        }
    }

    void Oestroy()
    {
        Container?.Dispose();
        Container = null;
    }
}
