using UnityEngine;

public static class SoloBilliardsBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if (Object.FindObjectOfType<SoloBilliardsApp>() != null)
        {
            return;
        }

        var root = new GameObject("Solo Billiards App");
        Object.DontDestroyOnLoad(root);
        root.AddComponent<SoloBilliardsApp>();
    }
}
