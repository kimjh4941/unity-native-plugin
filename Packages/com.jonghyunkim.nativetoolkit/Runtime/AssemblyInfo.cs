using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("NativeToolkit.Runtime.Tests")]

// PlayMode tests need the Editor-only IosClipboardManager.ResetForTests seam to isolate the
// lifetime tombstone between tests; without it a single destroy test would reject every later one.
[assembly: InternalsVisibleTo("NativeToolkit.Runtime.PlayModeTests")]

// The macOS VM harness (Assets/NativeToolkitMacHarness) reads MacNativeToolkitCApi and the unavailable
// messages (artifact/topics/macos-c-abi-2, 3-S design v3, 1.3).
[assembly: InternalsVisibleTo("NativeToolkit.MacHarness")]
