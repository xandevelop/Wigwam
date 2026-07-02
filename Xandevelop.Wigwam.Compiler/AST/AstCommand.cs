using System;
using System.Collections.Generic;
using System.Linq;

namespace Xandevelop.Wigwam.Ast
{ 
    public class AstCommand : IAstStatement
    {
        public string Command { get; set; }
        public string Target => TargetArgument?.Value;
        public string Value => ValueArgument?.Value;

        public override string ToDebugString()
        {
            return $"Command: Command={Command} | {Arguments.ToDebugString()} | Description={Description}";
        }

        public string Description { get; set; }

        public AstArgumentCollection Arguments { get; set; } = new AstArgumentCollection();
        public AstCommandDefinition CommandDefinition { get; set; }

        public override IAstStatement CopyWithNewConditions(Dictionary<string, string> conditions)
        {
            // Used when a function is duplicated to satisfy a different set of preconditions.
            return new AstCommand { Command = this.Command, Arguments = this.Arguments, Description = this.Description,
                CommandDefinition = this.CommandDefinition,
                SourceCode = this.SourceCode
            };
        }

        public AstArgument TargetArgument => Arguments["target"];
        public AstArgument ValueArgument => Arguments["value"];
    }

    
}
