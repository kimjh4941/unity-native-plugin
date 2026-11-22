using System.Runtime.CompilerServices;

// EditMode tests reach the build helpers that are internal to the Editor assembly
// (AndroidGradleDependencies.Patch and its list, XcframeworkPin).
[assembly: InternalsVisibleTo("NativeToolkit.Runtime.Tests")]

// The iOS and macOS build steps read Plugins/iOS/VERSION.txt and Plugins/macOS/VERSION.txt through XcframeworkPin.
[assembly: InternalsVisibleTo("NativeToolkit.BuildProcessors.Editor")]
[assembly: InternalsVisibleTo("NativeToolkit.BuildTools.Editor")]
