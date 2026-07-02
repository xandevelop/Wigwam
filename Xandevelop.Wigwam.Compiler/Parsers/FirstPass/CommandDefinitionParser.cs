using System.Collections.Generic;
using System.Linq;
using Xandevelop.Wigwam.Ast;
using Xandevelop.Wigwam.Compiler.Extensions;
using Xandevelop.Wigwam.Compiler.Scanners;

namespace Xandevelop.Wigwam.Compiler.Parsers
{
    public class CommandDefinitionParser : ILineParser
    {
        public string Name => "Command Definition";

        public int OrderNumber => 1;

        public bool IsMatch(Line line)
        {
            return line.Command == "cmd" || line.Command == "command";
        }

        // command | <name> { | <formal parameter>[=default] } [# description]
        // e.g. command | click | target       # Click on a control
        public void Parse(AstBuilder ast, Line line)
        {
            string nameBlock = line.Blocks.FirstOrDefault();
            if (string.IsNullOrWhiteSpace(nameBlock))
            {
                ast.AddError(StandardMessages.CommandDefinitionMustSpecifyName(line));
                return;
            }

            // Allow both "command | click | ..." and the older "command | name=click | ..." style
            var nameArg = Scanner.ScanSingleArgument(nameBlock);
            string name = (ArgumentScanner.NamesMatch(nameArg.Name, "name") ? nameArg.Value : nameBlock).Trim();

            AstCommandDefinition astCmd = new AstCommandDefinition
            {
                SourceCode = line,

                Name = name,
                Description = line.CommentBlock,
            };

            astCmd.FormalParameters = new FormalParameterScanner().Scan(line);

            ast.AddCommandDefinition(astCmd);
        }
        ArgumentScanner Scanner { get; } = new ArgumentScanner { AllowExtraArguments = true };
    }
}
