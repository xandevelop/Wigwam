using System;
using System.Linq;
using Xandevelop.Wigwam.Compiler;
using Xandevelop.Wigwam.OutputTargets;

namespace Xandevelop.Wigwam.TestConsole
{
    // Scratch console for trying the compiler out while developing.
    // For the real command line tool see Xandevelop.Wigwam.Outputs (builds as "wigwam").
    class Program
    {
        static void Main(string[] args)
        {
            // A complete Wigwam program: commands (with their translations), implementation
            // functions, controls, and a business-readable test - all in one string.
            const string script = @"
command | open | url                     # Open a page in the browser
	emit | english | Open the browser at {url}
	emit | selenium-csharp | Driver.Navigate().GoToUrl({url});
	emit | playwright-typescript | await page.goto({url});

command | type | target | value          # Type a value into a control
	emit | english | Type {value} into {target}
	emit | selenium-csharp | Driver.FindElement({target}).SendKeys({value});
	emit | playwright-typescript | await page.locator({target}).fill({value});

command | click | target                 # Click on a control
	emit | english | Click {target}
	emit | selenium-csharp | Driver.FindElement({target}).Click();
	emit | playwright-typescript | await page.locator({target}).click();

test | I can log in
	open the login page
	log in as | Username = bob | Password = alligator1

func | open the login page
	open | https://www.example.com/login
	post | Current Page | Login

func | log in as | Username | Password
	pre | Current Page | Login
	type | ${Username Box} | ${Username}
	type | ${Password Box} | ${Password}
	click | ${Log In Button}

control | Username Box  | id = username  | friendly name = the username box
control | Password Box  | id = password  | friendly name = the password box
control | Log In Button | id = login     | friendly name = the log in button
";

            var compiler = Compiler.Compiler.DefaultCompiler();
            compiler.FileReader = new StringFileReader("demo.stpp", script);
            var (ast, messages) = compiler.Compile("demo.stpp");

            foreach (var m in messages)
            {
                Console.WriteLine($"{m.MessageType}: {m.Text} (line {m.SourceLineNumber}: {m.SourceLine})");
            }
            if (messages.Any(x => x.MessageType == CompileMessageType.Error)) return;

            foreach (var target in new TargetBase[] { new EnglishTarget(), new CSharpSeleniumTarget(), new TypeScriptPlaywrightTarget() })
            {
                Console.WriteLine($"===== {target.Name} =====");
                var result = target.Emit(ast);
                foreach (var m in result.Messages) Console.WriteLine($"{m.MessageType}: {m.Text}");
                Console.WriteLine(result.Output);
            }
        }
    }
}
