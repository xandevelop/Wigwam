using System.Linq;
using NUnit.Framework;
using Xandevelop.Wigwam.Compiler;
using Xandevelop.Wigwam.OutputTargets;

namespace XanDevelop.Wigwam.Tests
{
    // End-to-end tests of the cross-compilation pipeline: Wigwam source in, target language out.
    // Commands are declared (with their per-target translations) inside the scripts themselves,
    // exactly as a user library would - nothing is built into the compiler or the targets.
    [TestFixture]
    public class OutputTargetTests
    {
        private const string Library = @"
command | click | target                # Click on a control
	emit | english | Click {target}
	emit | selenium-csharp | Driver.FindElement({target}).Click();
	emit | playwright-typescript | await page.locator({target}).click();
	emit | selenese | click | {target}

command | type | target | value         # Type a value into a control
	emit | english | Type {value} into {target}
	emit | selenium-csharp | Driver.FindElement({target}).SendKeys({value});
	emit | playwright-typescript | await page.locator({target}).fill({value});
	emit | selenese | type | {target} | {value}

command | pause | milliseconds = 1000
	emit | english | Pause for {milliseconds:raw} milliseconds
	emit | selenium-csharp | System.Threading.Thread.Sleep({milliseconds:raw});
	emit | playwright-typescript | await page.waitForTimeout({milliseconds:raw});
";

        private Xandevelop.Wigwam.Ast.AstProgram Compile(string script)
        {
            var compiler = Compiler.DefaultCompiler();
            compiler.FileReader = new MockFileReader("script.stpp", script);
            compiler.AddLibrarySource("(library)", Library);
            var (ast, messages) = compiler.Compile("script.stpp");
            Assert.IsEmpty(messages.Where(x => x.MessageType == CompileMessageType.Error),
                "Unexpected compile errors: " + string.Join("; ", messages.Select(x => x.Text)));
            return ast;
        }

        private const string SimpleScript = @"
test | log in
	fill in the login form | Username = bob
	click | ${Login Button}

func | fill in the login form | Username
	type | ${Username Box} | ${Username}

control | Username Box  | id = username                    | friendly name = the username box
control | Login Button  | xpath = //button[@type='submit'] | friendly name = the login button
";

        [Test]
        public void English_UsesTemplatesFriendlyNamesAndArguments()
        {
            var result = new EnglishTarget().Emit(Compile(SimpleScript));

            Assert.IsFalse(result.HasErrors, string.Join("; ", result.Messages.Select(x => x.Text)));
            StringAssert.Contains("Test: log in", result.Output);
            StringAssert.Contains("fill in the login form (Username: bob)", result.Output);
            StringAssert.Contains("Type \"bob\" into the username box", result.Output);
            StringAssert.Contains("Click the login button", result.Output);
        }

        [Test]
        public void CSharpSelenium_ResolvesControlsToBySelectorsAndQuotesValues()
        {
            var result = new CSharpSeleniumTarget().Emit(Compile(SimpleScript));

            Assert.IsFalse(result.HasErrors, string.Join("; ", result.Messages.Select(x => x.Text)));
            StringAssert.Contains("public void LogIn()", result.Output);
            StringAssert.Contains("Driver.FindElement(By.Id(\"username\")).SendKeys(\"bob\");", result.Output);
            StringAssert.Contains("Driver.FindElement(By.XPath(\"//button[@type='submit']\")).Click();", result.Output);
        }

        [Test]
        public void PlaywrightTypeScript_ResolvesControlsToLocatorsAndQuotesValues()
        {
            var result = new TypeScriptPlaywrightTarget().Emit(Compile(SimpleScript));

            Assert.IsFalse(result.HasErrors, string.Join("; ", result.Messages.Select(x => x.Text)));
            StringAssert.Contains("test('log in', async ({ page }) => {", result.Output);
            StringAssert.Contains("await page.locator('#username').fill('bob');", result.Output);
            StringAssert.Contains("await page.locator('xpath=//button[@type=\\'submit\\']').click();", result.Output);
        }

        [Test]
        public void Selenese_BuildsSideFileWithCommandTargetValue()
        {
            var result = new SeleneseSideTarget().Emit(Compile(SimpleScript));

            Assert.IsFalse(result.HasErrors, string.Join("; ", result.Messages.Select(x => x.Text)));
            StringAssert.Contains("\"command\": \"type\"", result.Output);
            StringAssert.Contains("\"target\": \"id=username\"", result.Output);
            StringAssert.Contains("\"value\": \"bob\"", result.Output);
            StringAssert.Contains("\"target\": \"xpath=//button[@type='submit']\"", result.Output);
        }

        [Test]
        public void RawModifier_EmitsValueUnquoted()
        {
            var script = @"
test | wait a bit
	pause | 250
";
            var result = new CSharpSeleniumTarget().Emit(Compile(script));
            StringAssert.Contains("System.Threading.Thread.Sleep(250);", result.Output);

            var ts = new TypeScriptPlaywrightTarget().Emit(Compile(script));
            StringAssert.Contains("await page.waitForTimeout(250);", ts.Output);
        }

        [Test]
        public void DefaultParameterValue_IsUsedWhenArgumentOmitted()
        {
            var script = @"
test | wait a bit
	pause
";
            var result = new CSharpSeleniumTarget().Emit(Compile(script));
            StringAssert.Contains("System.Threading.Thread.Sleep(1000);", result.Output);
        }

        [Test]
        public void MissingTranslation_IsReportedWithCommandAndTarget()
        {
            var script = @"
test | wait a bit
	pause | 250
";
            var result = new SeleneseSideTarget().Emit(Compile(script)); // pause has no selenese emit in the test library

            Assert.IsTrue(result.HasErrors);
            var message = result.Messages.Single(x => x.MessageType == CompileMessageType.Error);
            StringAssert.Contains("pause", message.Text);
            StringAssert.Contains("selenese", message.Text);
        }

        [Test]
        public void TemplateRenderer_HandlesEscapedBraces()
        {
            string rendered = TemplateRenderer.Render("waitFor({{ timeout: {t:raw} }});", (name, mod) => name == "t" ? "500" : "?");
            Assert.AreEqual("waitFor({ timeout: 500 });", rendered);
        }

        [Test]
        public void TemplateRenderer_UnknownModifierIsPartOfName()
        {
            string rendered = TemplateRenderer.Render("{a}-{b:raw}", (name, mod) => name + "/" + (mod ?? "none"));
            Assert.AreEqual("a/none-b/raw", rendered);
        }
    }
}
