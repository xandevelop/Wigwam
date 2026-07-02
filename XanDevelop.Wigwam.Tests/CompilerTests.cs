using System.Collections.Generic;
using System.Linq;
using DeepEqual.Syntax;
using NUnit.Framework;
using Xandevelop.Wigwam.Ast;
using Xandevelop.Wigwam.Compiler;


namespace XanDevelop.Wigwam.Tests
{
    [TestFixture]
    public class CompilerTests
    {
        #region Test Helpers

        // Wigwam has no built-in commands - scripts get them from libraries.  These tests use a
        // small library so scripts can echo/click without declaring the commands themselves.
        private const string TestLibrary = @"
command | echo | target
command | click | target
";

        private (AstProgram ast, IEnumerable<CompileMessage> compileErrors) RunSingleFileScript(string script)
        {
            var fileReader = new MockFileReader("default", script);
            var compiler = Compiler.DefaultCompiler();
            compiler.FileReader = fileReader;
            compiler.AddLibrarySource("(test library)", TestLibrary);
            return compiler.Compile("default");
        }

        private IAstStatement Echo(string target, string description = null)
        {
            return new AstCommand
            {
                Command = "echo",
                Description = description,
                Arguments = new List<AstArgument> { new AstArgument { Name = "target", Value = target } }
            };
        }
        private IAstStatement Call(AstFunction function, List<AstArgument> arguments = null, string description = null)
        {
            if (arguments == null) arguments = new List<AstArgument>();

            return new AstFunctionCall
            {
                Function = function,
                Arguments = arguments,
                Description = description
            };
        }

        private void ExecuteTest(string script, AstProgram expectedProgram, IEnumerable<CompileMessage> expectedCompileErrors)
        {
            var actual = RunSingleFileScript(script);

            Assert.AreEqual(expectedCompileErrors.Count(), actual.compileErrors.Count(),
                "Compile error count mismatch: " + string.Join("; ", actual.compileErrors.Select(x => x.Text)));

            expectedProgram.WithDeepEqual(actual.ast)
                .IgnoreProperty(x => x.Name == "Method") // Avoid infinite recursion from things tracking their parents
                .IgnoreProperty(x => x.Name == "SourceLineForPatchup" || x.Name == "ConditionsWhenCalled" || x.Name == "ConditionsWhenCompiled") // Internal use only
                .IgnoreProperty(x => x.Name == "OverloadGeneratedFrom")
                .IgnoreProperty(x => x.Name == "CommandDefinitions" || x.Name == "CommandDefinition") // Command definitions come from the test library
                .IgnoreProperty(x => x.Name == "SourceCode" || x.Name == "SourceLine" || x.Name == "SourceFile" || x.Name == "SourceLineNumber")
                .Assert();
        }

        #endregion

        [Test]
        public void TestCanDefineSimpleTest_WithSourceTracking()
        {
            var script = "\ntest | hello world\necho | hello\n";

            var (ast, compileErrors) = RunSingleFileScript(script);

            Assert.IsEmpty(compileErrors.Where(x => x.MessageType == CompileMessageType.Error));

            var test = ast.Tests.Single();
            Assert.AreEqual("hello world", test.Name);
            Assert.AreEqual("default", test.SourceFile);
            Assert.AreEqual(2, test.SourceLineNumber);

            var command = (AstCommand)test.Statements.Single();
            Assert.AreEqual("echo", command.Command);
            Assert.AreEqual("hello", command.Target);
            Assert.AreEqual("default", command.SourceFile);
            Assert.AreEqual(3, command.SourceLineNumber);
        }



        [Test]
        public void TestCanDefineSimpleTest()
        {
            var script = @"
test | hello world
echo | hello
";
            var expectedProgram = new AstProgram
            {
                SourceFile = "default",
                Tests = new List<AstTest>
                {
                    new AstTest
                    {
                        Name = "hello world",
                        Statements = new List<IAstStatement>
                        {
                            Echo("hello")
                        }
                    }
                }
            };

            var expectedErrors = new List<CompileMessage>(); // No errors

            ExecuteTest(script, expectedProgram, expectedErrors);

        }

        [Test]
        public void CanDefineFunction()
        {
            var script = @"
func | say hello
echo | hello
";
            var (ast, compileErrors) = RunSingleFileScript(script);
            Assert.IsEmpty(compileErrors.Where(x => x.MessageType == CompileMessageType.Error));
            var function = ast.Functions.Single();
            Assert.AreEqual("say hello", function.Name);
            Assert.AreEqual(1, function.Statements.Count);
        }

        [Test]
        public void TestCanCallFunction_NoParameters_NoConditions()
        {
            var script = @"
test | hello world
say hello

func | say hello
echo | hello
";

            var func_say_hello = new AstFunction
            {
                Name = "say hello",
                Statements = new List<IAstStatement>
                {
                    Echo("hello")
                }
            };
            var test_hello_world = new AstTest
            {
                Name = "hello world",
                Statements = new List<IAstStatement>
                {
                    Call(func_say_hello)
                }
            };

            var expectedProgram = new AstProgram
            {
                SourceFile = "default",
                Functions = new List<AstFunction> { func_say_hello },
                Tests = new List<AstTest> { test_hello_world }
            };

            var expectedErrors = new List<CompileMessage>(); // No errors

            ExecuteTest(script, expectedProgram, expectedErrors);

        }


        [Test]
        public void TestIndirectPreConditions1()
        {
            var script = @"
test | i can log in
open login page
submit form

test | i can email admin
open contact page
submit form

func | open login page
echo | login page opened
post | page | login

func | open contact page
echo | contact page opened
post | page | contact

func | submit form
echo | submitting form
click submit

func | click submit
pre | page | login
echo | clicked submit on login page

func | click submit
pre | page | contact
echo | clicked submit on contact page
";
            var func_click_submit_login = new AstFunction
            {
                Name = "click submit",
                Statements = new List<IAstStatement>
                {
                    Echo("clicked submit on login page")
                },
                PreConditions = new List<AstPreCondition>
                {
                    new AstPreCondition { Variable = "page", Value="login", Comparison=PreConditionComparisonType.Equals }
                }
            };
            var func_click_submit_contact = new AstFunction
            {
                Name = "click submit",
                Statements = new List<IAstStatement>
                {
                    Echo("clicked submit on contact page")
                },
                PreConditions = new List<AstPreCondition>
                {
                    new AstPreCondition { Variable = "page", Value="contact", Comparison=PreConditionComparisonType.Equals }
                }
            };

            var func_submit_form_1 = new AstFunction
            {
                Name = "submit form",
                Statements = new List<IAstStatement>
                {
                    Echo("submitting form"),
                    Call(func_click_submit_login)
                }
            };

            // The second "submit form" is generated by the compiler because the function is called
            // again under different conditions (page=contact) and needs the other "click submit".
            var func_submit_form_2 = new AstFunction
            {
                Name = "submit form",
                Statements = new List<IAstStatement>
                {
                    Echo("submitting form"),
                    Call(func_click_submit_contact)
                },
                PreConditions = new List<AstPreCondition>
                { new AstPreCondition { Variable = "page", Value = "contact", Comparison=PreConditionComparisonType.Equals } }
            };

            var func_open_contact_page = new AstFunction
            {
                Name = "open contact page",
                Statements = new List<IAstStatement>
                {
                    Echo("contact page opened")
                },
                PostConditions = new List<AstPostCondition>
                { new AstPostCondition { Variable = "page", Value = "contact" } }
            };
            var func_open_login_page = new AstFunction
            {
                Name = "open login page",
                Statements = new List<IAstStatement>
                {
                    Echo("login page opened")
                },
                PostConditions = new List<AstPostCondition>
                { new AstPostCondition { Variable = "page", Value = "login" } }
            };



            var test_i_can_login = new AstTest
            {
                Name = "i can log in",
                Statements = new List<IAstStatement>
                {
                    Call(func_open_login_page),
                    Call(func_submit_form_1)
                }
            };
            var test_i_can_email_admin = new AstTest
            {
                Name = "i can email admin",
                Statements = new List<IAstStatement>
                {
                    Call(func_open_contact_page),
                    Call(func_submit_form_2)
                }
            };

            var expectedProgram = new AstProgram
            {
                SourceFile = "default",
                // Declaration order, with the compiler-generated overload of "submit form" appended at the end
                Functions = new List<AstFunction> { func_open_login_page, func_open_contact_page, func_submit_form_1, func_click_submit_login, func_click_submit_contact, func_submit_form_2 },
                Tests = new List<AstTest> { test_i_can_login, test_i_can_email_admin }
            };
            var expectedErrors = new List<CompileMessage>();

            ExecuteTest(script, expectedProgram, expectedErrors);
        }

        [Test]
        public void UnknownCommandOrFunction_ReportsError()
        {
            var script = @"
test | hello world
do something undefined
";
            var (ast, compileErrors) = RunSingleFileScript(script);
            Assert.IsTrue(compileErrors.Any(x => x.MessageType == CompileMessageType.Error && x.Text.Contains("do something undefined")));
        }

    }
}
