#nullable enable

namespace JonghyunKim.NativeToolkit.Runtime.macOS.Dialog
{
    using System;
    using System.Collections.Generic;

    // The icon of a macOS dialog. Stage 4 of the macOS C ABI move gave it the Mac prefix and this place
    // (artifact/topics/macos-c-abi-2, rename design v3, D-1); it was IconConfiguration in
    // JonghyunKim.NativeToolkit.Runtime.Common. No guard, as before (D-9). ToString() and the messages of
    // MacDialogCApi still say "IconConfiguration", as 1.x did (D-11).

    /// <summary>
    /// Configuration for specifying icons in various formats and styles.
    /// Supports system symbols, file paths, named images, app icons, and system images,
    /// along with rendering modes, colors, sizes, weights, and scales.
    /// </summary>
    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(false, sourceNamespace: "JonghyunKim.NativeToolkit.Runtime.Common", sourceClassName: "IconConfiguration")]
    public class MacIconConfiguration
    {
        public enum IconType
        {
            SystemSymbol,
            FilePath,
            NamedImage,
            AppIcon,
            SystemImage
        }

        public enum RenderingMode
        {
            Monochrome,
            Hierarchical,
            Palette,
            Multicolor
        }

        public enum Weight
        {
            UltraLight,
            Thin,
            Light,
            Regular,
            Medium,
            Semibold,
            Bold,
            Heavy,
            Black
        }

        public enum Scale
        {
            Small,
            Medium,
            Large
        }

        public IconType type;
        public string? value;
        public RenderingMode? mode;
        public List<string> colors;
        public float? size;
        public Weight? weight;
        public Scale? scale;

        public MacIconConfiguration(
            IconType type,
            string? value = null,
            RenderingMode? mode = null,
            IEnumerable<string>? colors = null,
            float? size = null,
            Weight? weight = null,
            Scale? scale = null)
        {
            this.type = type;
            this.value = value;
            this.mode = mode;
            this.colors = colors != null ? new List<string>(colors) : new List<string>();
            this.size = size;
            this.weight = weight;
            this.scale = scale;
        }

        public override string ToString()
        {
            return $"IconConfiguration(type={type}, value={value}, mode={mode}, colors=[{string.Join(", ", colors)}], size={size}, weight={weight}, scale={scale})";
        }
    }
}
