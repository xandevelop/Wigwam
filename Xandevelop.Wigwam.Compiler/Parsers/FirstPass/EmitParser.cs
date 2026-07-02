using System.Linq;
using Xandevelop.Wigwam.Ast;
using Xandevelop.Wigwam.Compiler.Scanners;

namespace Xandevelop.Wigwam.Compiler.Parsers
{
    // Attaches a target-language translation to the command definition currently being declared.
    //
    //   command | click | target      # Click on a control or element
    //       emit | english | Click {target}
    //       emit | selenium-csharp | Driver.FindElement({target}).Click();
    //
    // The template is everything after the second pipe, verbatim (it may itself contain pipes,
    // e.g. selenese templates), so it is read from Line.LineWithoutComment rather than Blocks.
    public class EmitParser : ILineParser
    {
        public string Name => "Emit";

        public int OrderNumber => 1;

        public bool IsMatch(Line line)
        {
            return line.Command == "emit" || line.Command == "translate" || line.Command == "translation";
        }

        public void Parse(AstBuilder ast, Line line)
        {
            if (ast.CurrentCommandDefinition == null)
            {
                ast.AddError(StandardMessages.EmitOutsideOfCommandDefinition(line));
                return;
            }

            string target = line.Blocks.FirstOrDefault();
            if (string.IsNullOrWhiteSpace(target))
            {
                ast.AddError(StandardMessages.EmitMustSpecifyTarget(line));
                return;
            }

            string template = ExtractTemplate(line);
            if (template == null)
            {
                ast.AddError(StandardMessages.EmitMustSpecifyTemplate(line));
                return;
            }

            if (ast.CurrentCommandDefinition.FindTranslation(target) != null)
            {
                ast.AddError(StandardMessages.EmitDuplicateTarget(line, ast.CurrentCommandDefinition.Name, target));
                return;
            }

            ast.CurrentCommandDefinition.Translations.Add(new AstCommandTranslation
            {
                SourceCode = line,
                Target = target.Trim(),
                Template = template
            });
        }

        // The template is the raw text after the second pipe.  We can't use Blocks because the
        // template may contain '|' itself (selenese) and spacing matters in code targets.
        private string ExtractTemplate(Line line)
        {
            string raw = line.LineWithoutComment ?? line.SourceLine;
            int firstPipe = raw.IndexOf('|');
            if (firstPipe < 0) return null;
            int secondPipe = raw.IndexOf('|', firstPipe + 1);
            if (secondPipe < 0) return null;
            return raw.Substring(secondPipe + 1).Trim();
        }
    }
}
