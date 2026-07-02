using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Xandevelop.Wigwam.Ast;

namespace Xandevelop.Wigwam.OutputTargets
{
    // Cross-compiles the suite to a Selenium IDE (.side) project file.
    //
    // Selenese is itself pipe-separated, so templates for this target look like the language:
    //   emit | selenese | click | {target}
    //   emit | selenese | type | {target} | {value}
    // The rendered template is split into command / target / value.
    public class SeleneseSideTarget : TargetBase
    {
        public override string Name => "selenese";
        public override string FileExtension => ".side";

        // ${...} is legitimate Selenium IDE runtime syntax, so pass it through untouched.
        protected override bool WarnOnUnresolvedVariables => false;

        private SideTest TestFile;
        private Test CurrentTest;

        public string BaseUrl { get; set; } = "https://www.example.com";

        protected override void WriteFileHeader(AstProgram program)
        {
            var suite = new Suite { Id = Guid.NewGuid(), Name = "DefaultSuite", Tests = new List<Guid>() };
            string name = System.IO.Path.GetFileNameWithoutExtension(program.SourceFile ?? "") ?? "testsuite";
            TestFile = new SideTest
            {
                Id = Guid.NewGuid(),
                Name = string.IsNullOrWhiteSpace(name) ? "testsuite" : name,
                Url = BaseUrl,
                Urls = new List<string> { BaseUrl },
                Suites = new List<Suite> { suite },
                Version = "2.0"
            };
        }

        protected override void WriteTestHeader(AstTest test)
        {
            CurrentTest = new Test { Id = Guid.NewGuid(), Name = test.Name, Commands = new List<Command>() };
            TestFile.Tests.Add(CurrentTest);
            TestFile.Suites.First().Tests.Add(CurrentTest.Id);
        }

        protected override void WriteFunctionCallStart(AstFunctionCall call, Dictionary<string, string> callVars, int depth)
        {
            // No structure in .side files - function boundaries become comments on the next command instead.
            pendingComment = call.Function.Name;
        }

        private string pendingComment;

        protected override void WriteCommand(AstCommand command, string renderedTemplate, int depth)
        {
            var parts = renderedTemplate.Split(new[] { '|' }, 3).Select(x => x.Trim()).ToList();

            var sideCommand = new Command
            {
                Id = Guid.NewGuid(),
                CommandCommand = parts.ElementAtOrDefault(0) ?? "",
                Target = parts.ElementAtOrDefault(1) ?? "",
                Value = parts.ElementAtOrDefault(2) ?? "",
                Comment = command.Description ?? pendingComment
            };
            pendingComment = null;

            CurrentTest.Commands.Add(sideCommand);
        }

        protected override void WriteFileFooter(AstProgram program)
        {
            Output.Append(JsonConvert.SerializeObject(TestFile, Formatting.Indented));
        }

        protected override string RenderControl(AstControlDeclaration control)
        {
            switch (control.Strategy)
            {
                case SelectorStrategy.Id: return "id=" + control.Selector;
                case SelectorStrategy.Css: return "css=" + control.Selector;
                case SelectorStrategy.XPath:
                default: return "xpath=" + control.Selector;
            }
        }
    }

    #region .side file format

    public class SideTest
    {
        [JsonProperty("id")]
        public Guid Id { get; set; }

        [JsonProperty("version")]
        public string Version { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("url")]
        public string Url { get; set; }

        [JsonProperty("tests")]
        public List<Test> Tests { get; set; } = new List<Test>();

        [JsonProperty("suites")]
        public List<Suite> Suites { get; set; }

        [JsonProperty("urls")]
        public List<string> Urls { get; set; }

        [JsonProperty("plugins")]
        public List<object> Plugins { get; set; } = new List<object>();
    }

    public class Suite
    {
        [JsonProperty("id")]
        public Guid Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("persistSession")]
        public bool PersistSession { get; set; }

        [JsonProperty("parallel")]
        public bool Parallel { get; set; }

        [JsonProperty("timeout")]
        public long Timeout { get; set; } = 300;

        [JsonProperty("tests")]
        public List<Guid> Tests { get; set; }
    }

    public class Test
    {
        [JsonProperty("id")]
        public Guid Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("commands")]
        public List<Command> Commands { get; set; } = new List<Command>();
    }

    public class Command
    {
        [JsonProperty("id")]
        public Guid Id { get; set; }

        [JsonProperty("comment")]
        public string Comment { get; set; }

        [JsonProperty("command")]
        public string CommandCommand { get; set; }

        [JsonProperty("target")]
        public string Target { get; set; }

        [JsonProperty("targets")]
        public List<List<string>> Targets { get; set; } = new List<List<string>>();

        [JsonProperty("value")]
        public string Value { get; set; }
    }

    #endregion
}
