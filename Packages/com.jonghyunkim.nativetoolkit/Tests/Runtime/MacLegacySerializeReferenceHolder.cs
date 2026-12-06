#nullable enable

namespace JonghyunKim.NativeToolkit.Tests
{
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// Holds [SerializeReference] values for MacMovedFromTests: the YAML there was saved through this holder
    /// before stage 4 of the macOS C ABI move renamed the types it holds (rename design v3, D-10). It names
    /// no macOS type, so it compiled the same before and after the rename.
    /// </summary>
    public sealed class MacLegacySerializeReferenceHolder : ScriptableObject
    {
        [SerializeReference] public List<object> values = new List<object>();
    }
}
