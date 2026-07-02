using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Xandevelop.Wigwam.Ast;
using Xandevelop.Wigwam.Compiler;
using Xandevelop.Wigwam.Compiler.Parsers;

namespace Xandevelop.Wigwam.OutputTargets
{
    public class EmitResult
    {
        public string Output { get; set; }
        public List<CompileMessage> Messages { get; } = new List<CompileMessage>();
        public bool HasErrors => Messages.Any(m => m.MessageType == CompileMessageType.Error);
    }

    // Base class for all output targets.
    //
    // Walks a compiled program test by test, inlining function calls, resolving variables and
    // controls, and rendering each command through the "emit | <target> | <template>" translation
    // that the script's libraries declared for this target.  The engine has no knowledge of any
    // particular command - if a command has no translation for this target, that's a reportable
    // error in the script/library, not something the engine works around.
    public abstract class TargetBase
    {
        // The translation key looked up in command definitions, e.g. "selenium-csharp".
        public abstract string Name { get; }

        public virtual string FileExtension => ".txt";

        protected StringBuilder Output { get; private set; }
        protected AstProgram Program { get; private set; }
        protected EmitResult Result { get; private set; }

        public EmitResult Emit(AstProgram program)
        {
            Program = program;
            Result = new EmitResult();
            Output = new StringBuilder();

            WriteFileHeader(program);
            foreach (var test in program.Tests)
            {
                WriteTestHeader(test);
                EmitStatements(test.Statements, new Dictionary<string, string>(), 0);
                WriteTestFooter(test);
            }
            WriteFileFooter(program);

            Result.Output = Output.ToString();
            return Result;
        }

        private void EmitStatements(List<IAstStatement> statements, Dictionary<string, string> vars, int depth)
        {
            foreach (var statement in statements)
            {
                if (statement is AstCommand cmd)
                {
                    EmitCommand(cmd, vars, depth);
                }
                else if (statement is AstFunctionCall call && call.Function != null)
                {
                    var callVars = BuildCallScope(call, vars);
                    WriteFunctionCallStart(call, callVars, depth);
                    EmitStatements(call.Function.Statements, callVars, depth + 1);
                    WriteFunctionCallEnd(call, callVars, depth);
                }
                else
                {
                    AddError(statement.SourceCode, $"Statement could not be resolved to a command or function: '{statement.SourceLine}'");
                }
            }
        }

        // A function call starts a fresh variable scope: parameter defaults first, then the
        // arguments actually passed (resolved against the caller's scope).
        private Dictionary<string, string> BuildCallScope(AstFunctionCall call, Dictionary<string, string> callerVars)
        {
            var result = new Dictionary<string, string>();
            foreach (var p in call.Function.FormalParameters.Where(x => x.HasDefault))
            {
                result[p.Name] = p.DefaultValue;
            }
            foreach (var a in call.Arguments ?? Enumerable.Empty<AstArgument>().ToList())
            {
                if (a.Name == null) continue;
                result[a.Name] = a.FillVariables(callerVars);
            }
            return result;
        }

        private void EmitCommand(AstCommand cmd, Dictionary<string, string> vars, int depth)
        {
            var definition = cmd.CommandDefinition;
            var translation = definition?.FindTranslation(Name);
            if (translation == null)
            {
                AddError(cmd.SourceCode, $"Command '{cmd.Command}' has no translation for target '{Name}'.  Add an 'emit | {Name} | <template>' line to its definition{DefinitionLocation(definition)}.");
                return;
            }

            string rendered = TemplateRenderer.Render(translation.Template, (placeholderName, modifier) =>
            {
                var arg = cmd.Arguments[placeholderName];
                if (arg == null)
                {
                    AddError(translation.SourceCode, $"Template for command '{cmd.Command}' references '{{{placeholderName}}}' but the command has no such parameter.");
                    return "";
                }

                string value = arg.FillVariables(vars) ?? "";
                var control = FindControl(value);

                if (control == null && WarnOnUnresolvedVariables && value.Contains("${"))
                {
                    AddWarning(cmd.SourceCode, $"'{value}' contains a variable that is not an argument, declared control, or parameter default.");
                }

                switch (modifier)
                {
                    case "raw": return control != null ? control.Selector : value;
                    case "literal": return RenderLiteral(value);
                    default: return control != null ? RenderControl(control) : RenderValue(value);
                }
            });

            WriteCommand(cmd, rendered, depth);
        }

        // An argument whose entire value is ${Some Name} may refer to a declared control.
        protected AstControlDeclaration FindControl(string value)
        {
            string name = StripVariableSyntax(value);
            if (name == null) return null;
            return Program.Controls.FirstOrDefault(c => string.Equals(StripVariableSyntax(c.Name) ?? c.Name?.Trim(), name, StringComparison.OrdinalIgnoreCase));
        }

        // "${Login Button}" -> "Login Button"; anything else -> null
        private static string StripVariableSyntax(string value)
        {
            if (value == null) return null;
            string v = value.Trim();
            if (!v.StartsWith("${") || !v.EndsWith("}")) return null;
            string inner = v.Substring(2, v.Length - 3).Trim();
            if (inner.Length == 0 || inner.Contains("${")) return null;
            return inner;
        }

        private static string DefinitionLocation(AstCommandDefinition definition)
        {
            if (definition?.SourceCode == null) return "";
            return $" ({definition.SourceFile} line {definition.SourceLineNumber})";
        }

        #region Overridables - how this target formats things

        protected virtual void WriteFileHeader(AstProgram program) { }
        protected virtual void WriteFileFooter(AstProgram program) { }
        protected virtual void WriteTestHeader(AstTest test) { }
        protected virtual void WriteTestFooter(AstTest test) { }
        protected virtual void WriteFunctionCallStart(AstFunctionCall call, Dictionary<string, string> callVars, int depth) { }
        protected virtual void WriteFunctionCallEnd(AstFunctionCall call, Dictionary<string, string> callVars, int depth) { }

        protected abstract void WriteCommand(AstCommand command, string renderedTemplate, int depth);

        // How a plain argument value is rendered when substituted into a template (default placeholder style).
        protected virtual string RenderValue(string value) => value;

        // How a value is rendered when the template forces {name:literal}.
        protected virtual string RenderLiteral(string value) => value;

        // How a reference to a declared control is rendered.
        protected virtual string RenderControl(AstControlDeclaration control) => control.Selector;

        // Selenese-style targets keep ${...} as legitimate runtime syntax; code targets usually don't.
        protected virtual bool WarnOnUnresolvedVariables => true;

        #endregion

        #region Message helpers

        protected void AddError(Compiler.Scanners.Line source, string text) => AddMessage(CompileMessageType.Error, source, text);
        protected void AddWarning(Compiler.Scanners.Line source, string text) => AddMessage(CompileMessageType.Warning, source, text);

        private void AddMessage(CompileMessageType type, Compiler.Scanners.Line source, string text)
        {
            Result.Messages.Add(new CompileMessage
            {
                MessageType = type,
                SourceFile = source?.SourceFile,
                SourceLine = source?.SourceLine,
                SourceLineNumber = source?.SourceLineNumber ?? 0,
                Text = text
            });
        }

        #endregion

        // Handy for targets that generate identifiers from test names.
        protected static string ToIdentifier(string name, string fallback)
        {
            if (string.IsNullOrWhiteSpace(name)) return fallback;
            var sb = new StringBuilder();
            bool upperNext = true;
            foreach (char c in name)
            {
                if (char.IsLetterOrDigit(c))
                {
                    sb.Append(upperNext ? char.ToUpperInvariant(c) : c);
                    upperNext = false;
                }
                else
                {
                    upperNext = true;
                }
            }
            if (sb.Length == 0) return fallback;
            if (char.IsDigit(sb[0])) sb.Insert(0, '_');
            return sb.ToString();
        }
    }
}
