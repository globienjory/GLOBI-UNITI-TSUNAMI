using UnityEngine;
public static class GlobiAutoStart
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartGame()
    {
        if (Object.FindObjectOfType<GlobiRunner>() == null)
            new GameObject("GLOBI TEAM Game").AddComponent<GlobiRunner>();
    }
}