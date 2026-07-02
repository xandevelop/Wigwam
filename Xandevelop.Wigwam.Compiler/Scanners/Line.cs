using System.Collections.Generic;

namespace Xandevelop.Wigwam.Compiler.Scanners
{
    public class Line
    {
        public string SourceFile { get; set; }
        public string SourceLine { get; set; }
        public int SourceLineNumber { get; set; }


        public string Command { get; set; }
        public List<string> Blocks { get; set; } = new List<string>(); // Strings after command.
        public string CommentBlock { get; set; }

        // The line with any trailing comment removed but pipes and spacing preserved.
        // Parsers that need raw text (e.g. emit templates, which may legitimately contain '|') read this instead of Blocks.
        public string LineWithoutComment { get; set; }
    }
}
