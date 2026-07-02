using System;
using System.Collections.Generic;
using System.Linq;

namespace Xandevelop.Wigwam.Ast
{
    public class AstCommandDefinition : AstBase
    {
        public override string ToDebugString()
        {
            return $"Command Definition: {Name} ({string.Join(", ", FormalParameters.Select(x => x.Name))})";
        }
        public string Name { get; set; }
        public string Description { get; set; }
        public List<AstFormalParameter> FormalParameters { get; set; } = new List<AstFormalParameter>();

        // How this command is written in each target language.  Populated from "emit | target | template" lines.
        // Commands carry their own translations - output targets never hard code command names.
        public List<AstCommandTranslation> Translations { get; set; } = new List<AstCommandTranslation>();

        public AstCommandTranslation FindTranslation(string targetName)
        {
            return Translations.FirstOrDefault(x => string.Equals(x.Target?.Trim(), targetName?.Trim(), StringComparison.OrdinalIgnoreCase));
        }
    }

    // A single "emit | target | template" rule attached to a command definition.
    // Template placeholders: {param name} renders the argument in the target's default style
    // (string literal / selector / plain text), {param name:raw} renders it verbatim,
    // {param name:literal} forces a string literal.  {{ and }} are literal braces.
    public class AstCommandTranslation : AstBase
    {
        public override string ToDebugString()
        {
            return $"Translation: {Target} -> {Template}";
        }
        public string Target { get; set; }
        public string Template { get; set; }
    }
}
