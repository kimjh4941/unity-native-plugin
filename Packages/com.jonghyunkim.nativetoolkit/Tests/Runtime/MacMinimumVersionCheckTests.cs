#nullable enable

using NUnit.Framework;
using JonghyunKim.NativeToolkit.Editor.macOS;

namespace JonghyunKim.NativeToolkit.Tests
{
    /// <summary>
    /// Layer 1 tests for <see cref="MacMinimumVersionCheck.Check"/>: macOS builds below 15.0 stop
    /// (artifact/topics/macos-c-abi-2, MU-5; 3-S design v3, 1.5).
    /// </summary>
    public sealed class MacMinimumVersionCheckTests
    {
        [TestCase("15.0")]
        [TestCase("15")]
        [TestCase("15.0.1")]
        [TestCase("26.0")]
        [TestCase(" 15.4 ")]
        public void Check_15OrLater_Passes(string minimum)
        {
            Assert.That(MacMinimumVersionCheck.Check(minimum), Is.Null);
        }

        [TestCase("14.6")]
        [TestCase("12.0")]
        [TestCase("11")]
        public void Check_Below15_StopsAndSaysWhatToSet(string minimum)
        {
            string? error = MacMinimumVersionCheck.Check(minimum);

            Assert.That(error, Does.Contain("15.0 or later"));
            Assert.That(error, Does.Contain(minimum));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("fifteen")]
        [TestCase("15.x")]
        public void Check_Unreadable_Stops(string? minimum)
        {
            Assert.That(MacMinimumVersionCheck.Check(minimum), Does.Contain("cannot be read"));
        }
    }
}
