using System.Collections.Generic;
using System.Linq;
using Xandevelop.Wigwam.Ast;

namespace Xandevelop.Wigwam.OutputTargets
{
    // Plain English narrative of the test suite, for business review of coverage.
    // Wording comes entirely from each command's "emit | english | ..." template and from
    // the (already English-like) test and function names.
    public class EnglishTarget : TargetBase
    {
        public override string Name => "english";
        public override string FileExtension => ".txt";

        protected override void WriteTestHeader(AstTest test)
        {
            if (Output.Length > 0) Output.AppendLine();
            Output.AppendLine($"Test: {test.Name}");
            if (!string.IsNullOrWhiteSpace(test.Description)) Output.AppendLine($"  ({test.Description})");
        }

        protected override void WriteFunctionCallStart(AstFunctionCall call, Dictionary<string, string> callVars, int depth)
        {
            string args = FormatArguments(call);
            string line = call.Function.Name + args;
            if (!string.IsNullOrWhiteSpace(call.Description)) line += " - " + call.Description;
            Output.AppendLine(Indent(depth) + line);
        }

        protected override void WriteCommand(AstCommand command, string renderedTemplate, int depth)
        {
            string line = renderedTemplate;
            if (!string.IsNullOrWhiteSpace(command.Description)) line += " - " + command.Description;
            Output.AppendLine(Indent(depth) + line);
        }

        protected override string RenderValue(string value) => "\"" + value + "\"";

        protected override string RenderControl(AstControlDeclaration control)
            => string.IsNullOrWhiteSpace(control.FriendlyName) ? control.Name : control.FriendlyName;

        private string FormatArguments(AstFunctionCall call)
        {
            var args = (call.Arguments ?? new List<AstArgument>()).Where(x => x.Name != null && x.Value != null).ToList();
            if (args.Count == 0) return "";
            return " (" + string.Join(", ", args.Select(x => $"{x.Name}: {x.Value}")) + ")";
        }

        private static string Indent(int depth) => new string(' ', (depth + 1) * 4);
    }
}
