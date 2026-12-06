#nullable enable

using System;
using JonghyunKim.NativeToolkit.MacHarness.Editor;
using NUnit.Framework;

namespace JonghyunKim.NativeToolkit.MacHarness.Tests
{
    /// <summary>The pure parts of the macOS VM test harness (VM test harness design v3, HM-1, HM-3, HM-4, HM-8).</summary>
    public sealed class MacHarnessProtocolTests
    {
        private const string Run = "0123456789abcdef0123456789abcdef";
        private const string Token = "fedcba9876543210fedcba9876543210";

        [Test]
        public void Hello_CarriesGenerationPidPathAndToken()
        {
            string line = MacHarnessProtocol.Hello(Run, 2, "com.jonghyunkim.nativetoolkit.mactest", 4242, "/Users/admin/ntk unity/A.app", Token);
            Assert.AreEqual($"HELLO {Run} 2 com.jonghyunkim.nativetoolkit.mactest 4242 {MacHarnessProtocol.Base64("/Users/admin/ntk unity/A.app")} {Token}", line);
        }

        [Test]
        public void Hello_RefusesBadValues()
        {
            Assert.Throws<ArgumentException>(() => MacHarnessProtocol.Hello("x", 1, "a.b", 1, "/a", Token));
            Assert.Throws<ArgumentOutOfRangeException>(() => MacHarnessProtocol.Hello(Run, 0, "a.b", 1, "/a", Token));
            Assert.Throws<ArgumentException>(() => MacHarnessProtocol.Hello(Run, 1, "a b", 1, "/a", Token));
            Assert.Throws<ArgumentException>(() => MacHarnessProtocol.Hello(Run, 1, "a.b", 1, "/a", "ABC"));
        }

        [Test]
        public void Ready_MatchesRunAndGenerationOnly()
        {
            Assert.IsTrue(MacHarnessProtocol.IsReady($"READY {Run} 2", Run, 2));
            Assert.IsFalse(MacHarnessProtocol.IsReady($"READY {Run} 1", Run, 2));
            Assert.IsFalse(MacHarnessProtocol.IsReady($"READY {Token} 2", Run, 2));
            Assert.IsFalse(MacHarnessProtocol.IsReady($"READY {Run} 2\n", Run, 2));
        }

        [Test]
        public void Request_KeysByGenerationAndNumber()
        {
            Assert.AreEqual("2:7 alert-tap U2Vjb25k", MacHarnessProtocol.Request(2, 7, "alert-tap", new[] { MacHarnessProtocol.Base64("Second") }));
            Assert.AreEqual("1:1 ping", MacHarnessProtocol.Request(1, 1, "ping", Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => MacHarnessProtocol.Request(1, 1, "Alert", Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => MacHarnessProtocol.Request(1, 1, "ping", new[] { "a b" }));
            Assert.Throws<ArgumentException>(() => MacHarnessProtocol.Request(1, 1, "ping", new[] { "" }));
            Assert.Throws<ArgumentOutOfRangeException>(() => MacHarnessProtocol.Request(1, 0, "ping", Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => MacHarnessProtocol.Request(1, 1, "ping", new[] { new string('A', 5000) }));
        }

        [TestCase("1:3 ok", 1, 3, "ok")]
        [TestCase("2:10 ok armed", 2, 10, "ok armed")]
        [TestCase("1:1 fail not-found", 1, 1, "fail not-found")]
        public void TryParseAnswer_ReadsAnswers(string line, int gen, int number, string answer)
        {
            Assert.IsTrue(MacHarnessProtocol.TryParseAnswer(line, out int g, out int n, out string a));
            Assert.AreEqual((gen, number, answer), (g, n, a));
        }

        [TestCase("3 ok")]
        [TestCase("0:1 ok")]
        [TestCase("1:0 ok")]
        [TestCase("01:1 ok")]
        [TestCase("1:1 ok ")]
        [TestCase("1:1 fail Not Found")]
        [TestCase("1:1 fail")]
        [TestCase("1:1 maybe")]
        [TestCase("BYE ok")]
        public void TryParseAnswer_RefusesOtherLines(string line)
        {
            Assert.IsFalse(MacHarnessProtocol.TryParseAnswer(line, out _, out _, out _));
        }

        [Test]
        public void Success_AndValue()
        {
            Assert.IsTrue(MacHarnessProtocol.IsSuccess("ok"));
            Assert.IsTrue(MacHarnessProtocol.IsSuccess("ok pong"));
            Assert.IsFalse(MacHarnessProtocol.IsSuccess("fail timeout"));
            Assert.AreEqual("pong", MacHarnessProtocol.ValueOf("ok pong"));
            Assert.AreEqual("", MacHarnessProtocol.ValueOf("ok"));
            Assert.AreEqual(MacHarnessProtocol.ScreenAnswerTimeoutSeconds, MacHarnessProtocol.AnswerTimeoutFor("alert-tap"));
            Assert.AreEqual(MacHarnessProtocol.AnswerTimeoutSeconds, MacHarnessProtocol.AnswerTimeoutFor("ping"));
            Assert.AreEqual(MacHarnessProtocol.ScreenAnswerTimeoutSeconds, MacHarnessProtocol.AnswerTimeoutFor("banner-action"));
            Assert.AreEqual(MacHarnessProtocol.AnswerTimeoutSeconds, MacHarnessProtocol.AnswerTimeoutFor("pasteboard-write"));
        }

        [Test]
        public void Config_FromArgumentsAndBackThroughTheFile()
        {
            var config = MacHarnessConfig.FromArguments(new[]
            {
                "/x/NtkMacTest", "-ntkRun", Run, "-ntkPort", "47011", "-ntkSteps", "1:ping,1:cold-arm,2:cold-landed", "-ntkToken", Token,
            });
            Assert.IsNotNull(config);
            Assert.AreEqual(2, config!.LastGeneration);
            var again = MacHarnessConfig.FromFileText(config.ToFileText());
            Assert.AreEqual((Run, 47011, Token), (again.Run, again.Port, again.Token));
            Assert.AreEqual("1:ping,1:cold-arm,2:cold-landed", MacHarnessConfig.StepsText(again.Steps));
        }

        [Test]
        public void Config_NoArgumentsIsAColdStart()
        {
            Assert.IsNull(MacHarnessConfig.FromArguments(new[] { "/x/NtkMacTest", "-psn_0_1" }));
        }

        [Test]
        public void Config_RefusesPartialOrBadArguments()
        {
            Assert.Throws<FormatException>(() => MacHarnessConfig.FromArguments(new[] { "-ntkRun", Run }));
            Assert.Throws<FormatException>(() => MacHarnessConfig.FromArguments(new[] { "-ntkRun", Run, "-ntkPort", "80", "-ntkSteps", "1:ping", "-ntkToken", Token }));
            Assert.Throws<FormatException>(() => MacHarnessConfig.FromArguments(new[] { "-ntkRun", Run, "-ntkPort", "47011", "-ntkSteps", "1:ping", "-ntkToken" }));
        }

        [TestCase("2:ping")]
        [TestCase("1:ping,3:ping")]
        [TestCase("1:ping,2:a,1:b")]
        [TestCase("1:ping,1:ping")]
        [TestCase("1:Ping")]
        [TestCase("ping")]
        [TestCase("01:ping")]
        public void Steps_RefuseBadLists(string steps)
        {
            Assert.Throws<FormatException>(() => MacHarnessConfig.ParseSteps(steps));
        }

        [Test]
        public void Guard_VirtualMacNeedsBothValues()
        {
            Assert.IsTrue(MacHarnessGuard.IsVirtualMac(1, "VirtualMac2,1"));
            Assert.IsFalse(MacHarnessGuard.IsVirtualMac(0, "VirtualMac2,1"));
            Assert.IsFalse(MacHarnessGuard.IsVirtualMac(1, "Mac15,3"));
            Assert.IsFalse(MacHarnessGuard.IsVirtualMac(null, "VirtualMac2,1"));
            Assert.IsFalse(MacHarnessGuard.IsVirtualMac(1, null));
        }

        [Test]
        public void Guard_RefusesOutsideAVmFirst_ThenAForeignToken()
        {
            var config = new MacHarnessConfig(Run, 47011, MacHarnessConfig.ParseSteps("1:ping"), Token);
            Assert.AreEqual(MacHarnessGuard.NotAVm, MacHarnessGuard.RefusalReason(false, config, Token));
            Assert.AreEqual(MacHarnessGuard.NotAVm, MacHarnessGuard.RefusalReason(false, config, null));
            Assert.AreEqual(MacHarnessGuard.TokenMismatch, MacHarnessGuard.RefusalReason(true, config, null));
            Assert.AreEqual(MacHarnessGuard.TokenMismatch, MacHarnessGuard.RefusalReason(true, config, Run));
            Assert.IsNull(MacHarnessGuard.RefusalReason(true, config, Token));
        }

        [Test]
        public void Guard_ReadsTheTokenFromAnXmlInfoPlist()
        {
            string plist = $"<plist><dict>\n\t<key>CFBundleName</key>\n\t<string>NtkMacTest</string>\n\t<key>NTKTestBuildToken</key>\n\t<string>{Token}</string>\n</dict></plist>";
            Assert.AreEqual(Token, MacHarnessGuard.TokenInInfoPlist(plist));
            Assert.IsNull(MacHarnessGuard.TokenInInfoPlist("<plist><dict></dict></plist>"));
        }

        [Test]
        public void Results_GenerationsAppendAndDoneComesLast()
        {
            string lines = string.Join("\n",
                MacHarnessResults.GenerationLine(1, 100, "args"),
                MacHarnessResults.ItemLine("cold-arm", 1, MacHarnessResults.Pass, ""),
                MacHarnessResults.GenerationLine(2, 200, "file"),
                MacHarnessResults.ItemLine("cold-landed", 2, MacHarnessResults.Fail, "say \"x\"é"),
                "");
            var partial = MacHarnessResults.FromLines(Run, lines);
            Assert.IsFalse(partial.Done);
            Assert.AreEqual(
                $"{{\"run\":\"{Run}\",\"generations\":[{{\"gen\":1,\"pid\":100,\"source\":\"args\"}},{{\"gen\":2,\"pid\":200,\"source\":\"file\"}}]," +
                "\"items\":[{\"id\":\"cold-arm\",\"gen\":1,\"outcome\":\"pass\",\"detail\":\"\"},{\"id\":\"cold-landed\",\"gen\":2,\"outcome\":\"fail\",\"detail\":\"say \\\"x\\\"?\"}],\"done\":false}",
                partial.ToJson());
            Assert.IsTrue(MacHarnessResults.FromLines(Run, lines + MacHarnessResults.DoneLine + "\n").Done);
        }

        [Test]
        public void Results_RefuseUnknownLinesAndValues()
        {
            Assert.Throws<FormatException>(() => MacHarnessResults.FromLines(Run, "something\n"));
            Assert.Throws<ArgumentException>(() => MacHarnessResults.ItemLine("Bad Id", 1, MacHarnessResults.Pass, ""));
            Assert.Throws<ArgumentException>(() => MacHarnessResults.ItemLine("a", 1, "ok", ""));
        }

        [Test]
        public void MainCppGuard_GoesBeforeTheInstallAndIsIdempotent()
        {
            string source = string.Join("\n",
                "int PlayerMain(int argc, const char *argv[]);",
                "int main(int argc, const char *argv[])",
                "{",
                "    // native-toolkit: notification install (begin)",
                "    (void)ntk_notification_install();",
                "    // native-toolkit: notification install (end)",
                "    return PlayerMain(argc, argv);",
                "}",
                "");
            string patched = MacHarnessMainCppGuard.Apply(source);
            int guard = patched.IndexOf(MacHarnessMainCppGuard.GuardBegin, StringComparison.Ordinal);
            int install = patched.IndexOf("(void)ntk_notification_install();", StringComparison.Ordinal);
            Assert.That(guard, Is.GreaterThan(0).And.LessThan(install));
            Assert.That(patched, Does.StartWith(MacHarnessMainCppGuard.IncludeBegin));
            StringAssert.Contains("return 3;", patched);
            Assert.AreEqual(patched, MacHarnessMainCppGuard.Apply(patched));
        }

        [Test]
        public void MainCppGuard_WithoutInstallGoesBeforePlayerMain()
        {
            string patched = MacHarnessMainCppGuard.Apply("int main(int argc, const char *argv[])\n{\n    return PlayerMain(argc, argv);\n}\n");
            Assert.That(patched.IndexOf(MacHarnessMainCppGuard.GuardEnd, StringComparison.Ordinal),
                Is.LessThan(patched.IndexOf("return PlayerMain", StringComparison.Ordinal)));
            Assert.Throws<InvalidOperationException>(() => MacHarnessMainCppGuard.Apply("int main() { return 0; }\n"));
        }
    }
}
