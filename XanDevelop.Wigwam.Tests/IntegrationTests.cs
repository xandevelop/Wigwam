using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using NUnit.Framework;
using Xandevelop.Wigwam.Ast;
using Xandevelop.Wigwam.Compiler;

namespace XanDevelop.Wigwam.Tests
{
    // Runs every TestCases/*.stpp file through the compiler and compares a dump of the
    // resulting program against the matching *.stpp.expected file, plus the same again for
    // the inline cases in TestCases/tests.json.
    public class IntegrationTestsFromFile
    {
        [TestCaseSource(nameof(TestCases))]
        public void GeneralTest(TestCase testCase)
        {
            var fileReader = new FileReader();
            var compiler = Compiler.DefaultCompiler();
            compiler.FileReader = fileReader;
            var output = compiler.Compile(testCase.FileName);

            AssertProgramDumpMatches(testCase.Expect, output.ast, output.compileErrors);
        }

        public static IEnumerable TestCases()
        {
            var result = new List<TestCaseData>();
            var files = Directory.GetFiles(Path.Combine(Directory.GetCurrentDirectory(), "TestCases"), "*.stpp", SearchOption.AllDirectories);

            foreach (var f in files)
            {
                var exp = f + ".expected";
                if (!File.Exists(exp)) throw new Exception($"Expected file doesn't exist for test case {f}");

                var tcd = new TestCaseData(new TestCase
                {
                    FileName = f,
                    Expect = File.ReadAllText(exp)
                }).SetName("Test: " + new FileInfo(f).Name);
                result.Add(tcd);
            }

            if (result.Count == 0) throw new Exception("No file test cases found");
            return result;
        }

        [TestCaseSource(nameof(JsonTestCases))]
        public void JsonTest(JsonTestCase testCase)
        {
            var fileReader = new MockFileReader("a", testCase.Input);
            var compiler = Compiler.DefaultCompiler();
            compiler.FileReader = fileReader;
            var output = compiler.Compile("a");

            AssertProgramDumpMatches(testCase.Expect, output.ast, output.compileErrors);
        }

        public static IEnumerable JsonTestCases()
        {
            var result = new List<TestCaseData>();
            var file = Path.Combine(Directory.GetCurrentDirectory(), "TestCases", "tests.json");

            string content = File.ReadAllText(file);
            JsonTestCaseCollection caseList = JsonTestCaseCollection.FromJson(content);

            foreach (var f in caseList.Tests)
            {
                var tcd = new TestCaseData(f).SetName("Test: " + f.Name);
                result.Add(tcd);
            }

            if (result.Count == 0) throw new Exception("No json test cases found");
            return result;
        }

        internal static void AssertProgramDumpMatches(string expected, AstProgram program, IEnumerable<CompileMessage> compileErrors)
        {
            StringBuilder actual = new StringBuilder();
            foreach (var err in compileErrors)
            {
                string file = new FileInfo(err.SourceFile).Name;
                actual.AppendLine($"Error {err.SourceLineNumber} {err.SourceLine} {file} {err.MessageType} {err.Text}");
            }

            var programVisitor = new TestVisitor(actual);
            programVisitor.VisitBreadthFirst(program);

            string actString = Normalise(actual.ToString());
            string expString = Normalise(expected);

            Assert.AreEqual(expString, actString);
        }

        private static string Normalise(string s) => s.Replace("\r\n", "\n").TrimEnd('\r', '\n');

        public class JsonTestCaseCollection
        {
            [JsonProperty("tests")]
            public List<JsonTestCase> Tests { get; set; }
            public static JsonTestCaseCollection FromJson(string json) => JsonConvert.DeserializeObject<JsonTestCaseCollection>(json);
        }

        [DebuggerDisplay("{Name}")]
        public class JsonTestCase
        {
            [JsonProperty("name")]
            public string Name { get; set; }

            [JsonProperty("input")]
            public string Input { get; set; }

            [JsonProperty("expect")]
            public string Expect { get; set; }
        }

        public class TestCase
        {
            public string FileName { get; set; }
            public string Expect { get; set; }
        }

        public class TestVisitor : ProgramVisitorBase
        {
            StringBuilder Result;

            public TestVisitor(StringBuilder sb) : base()
            {
                Result = sb;
            }

            protected override void Visitor_Command(object sender, AstCommand e)
            {
                string extraArgs = string.Concat(
                    e.Arguments.Collection
                        .Where(x => x.Name != null && x.Name != "target" && x.Name != "value")
                        .Select(x => $" | {x.Name}={x.Value}"));
                Result.AppendLine($"    Command | command={e.Command} | target={e.Target} | value={e.Value}{extraArgs}");
            }

            protected override void Visitor_CommandDefinition(object sender, AstCommandDefinition e)
            {
                Result.AppendLine($"Command Definition | name={e.Name}");
                foreach (var t in e.Translations)
                {
                    Result.AppendLine($"    Emit | target={t.Target} | template={t.Template}");
                }
            }

            protected override void Visitor_Control(object sender, AstControlDeclaration e)
            {
                Result.AppendLine($"Define control | name={e.Name} | strategy={e.Strategy} | selector={e.Selector} | friendlyName={e.FriendlyName}");
            }

            protected override void Visitor_EndFunction(object sender, AstFunction e)
            {
                Result.AppendLine($"End Function {e.Name}");
                Result.AppendLine();
            }

            protected override void Visitor_EndFunctionCall(object sender, AstFunctionCall e)
            {
                Result.AppendLine($"    End Func Call {e.Function.Name}");
            }

            protected override void Visitor_EndTest(object sender, AstTest e)
            {
                Result.AppendLine($"End Test {e.Name}");
                Result.AppendLine();
            }

            protected override void Visitor_StartFunction(object sender, AstFunction e)
            {
                Result.AppendLine($"Start Function {e.Name}");
                foreach(var p in e.PreConditions)
                {
                    Result.AppendLine($"PRE: {p.Variable} {p.Comparison} {p.Value}");
                }
            }

            protected override void Visitor_StartFunctionCall(object sender, AstFunctionCall e)
            {
                Result.AppendLine($"    Start Func Call {e.Function.Name}");
            }

            protected override void Visitor_StartTest(object sender, AstTest e)
            {
                Result.AppendLine($"Start Test {e.Name}");
            }
        }
    }
}
