// macOS C ABI 1a-9: adds the probe to the check scene when the player starts (the probe type exists only
// in the player build, so the scene cannot reference it).
using UnityEngine;

public static class Ntk1a9Bootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Add()
    {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        new GameObject("Ntk1a9Probe").AddComponent<Ntk1a9Probe>();
#endif
    }
}
