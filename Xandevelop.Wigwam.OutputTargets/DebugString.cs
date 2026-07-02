using System;
using Xandevelop.Wigwam.Compiler;

namespace Xandevelop.Wigwam.OutputTargets
{
    // Raw dump of the compiled program, useful when debugging the compiler itself.
    public class DebugString
    {
        public string ToDebugString(Ast.AstProgram program)
        {
            Result = "";

            ProgramVisitor programVisitor = new ProgramVisitor();

            programVisitor.Command += (object sender, Ast.AstCommand command) => { Result += "    " + command.ToDebugString() + Environment.NewLine; };
            programVisitor.StartFunctionCall += (object sender, Ast.AstFunctionCall f) => { Result += "    Call " + f.Function?.Name + Environment.NewLine; };
            programVisitor.EndTest += (object sender, Ast.AstTest t) => { Result += "End of test" + Environment.NewLine; };
            programVisitor.StartTest += (object sender, Ast.AstTest t) => { Result += "Test " + t.Name + Environment.NewLine; };
            programVisitor.StartFunction += (object sender, Ast.AstFunction f) => { Result += "Function " + f.Name + Environment.NewLine; };
            programVisitor.EndFunction += (object sender, Ast.AstFunction f) => { Result += "End of function" + Environment.NewLine; };
            programVisitor.Control += (object sender, Ast.AstControlDeclaration c) => { Result += "Control " + c.Name + " (" + c.Strategy + "=" + c.Selector + ")" + Environment.NewLine; };
            programVisitor.CommandDefinition += (object sender, Ast.AstCommandDefinition d) => { Result += d.ToDebugString() + Environment.NewLine; };

            programVisitor.VisitBreadthFirst(program);

            return Result;
        }

        private string Result { get; set; }
    }
}
