using System.Collections.Generic;
using System.Linq;
using Xandevelop.Wigwam.Ast;
using Xandevelop.Wigwam.Compiler.Parsers;
using Xandevelop.Wigwam.Compiler.Scanners;

namespace Xandevelop.Wigwam.Compiler
{

    // Convert file(s) to AST
    public class Compiler
    {
        private Compiler() { }

        // should the C# code break when a compile error is found? Useful for debugging when you don't expect an error.
        public bool BreakOnError { get; set; }

        public static Compiler DefaultCompiler()
        {
            Compiler c = new Compiler();

            // Note: no commands (click, type, echo, ...) are built in.  All commands are declared in
            // Wigwam source files - typically a standard library brought in with "include", or via
            // AddLibraryFile/AddLibrarySource - together with their translations to each target language.

            c.LineParsers = new List<ILineParser>();
            c.LineParsers.Add(new InstructionParser());
            c.LineParsers.Add(new TestDeclarationParser());
            c.LineParsers.Add(new FunctionDeclarationParser());
            c.LineParsers.Add(new PreConditionParser());
            c.LineParsers.Add(new PostConditionParser());
            c.LineParsers.Add(new ControlDeclarationParser());
            c.LineParsers.Add(new CommandDefinitionParser());
            c.LineParsers.Add(new EmitParser());

            return c;
        }

        public IFileReader FileReader { get; set; } = new FileReader();

        public List<ILineParser> LineParsers { get; set; } = new List<ILineParser>();
        private List<ILineParser> OrderedLineParsers => LineParsers.OrderBy(x => x.OrderNumber).ThenBy(x => x.Name).ToList();

        #region Libraries

        // Library files are compiled before the main file, so scripts don't have to "include" them explicitly.
        private List<string> LibraryFiles { get; } = new List<string>();
        public void AddLibraryFile(string path) => LibraryFiles.Add(path);

        // Library sources let hosts (tests, web fiddles) provide library code without a file system.
        private List<(string Name, string Content)> LibrarySources { get; } = new List<(string, string)>();
        public void AddLibrarySource(string name, string content) => LibrarySources.Add((name, content));

        #endregion

        public (AstProgram ast, IEnumerable<CompileMessage> compileErrors) Compile(string filePath)
        {
            ProcessedPaths.Clear();

            AstBuilder astBuilder = new AstBuilder(filePath);
            astBuilder.BreakOnError = this.BreakOnError;

            foreach (var lib in LibrarySources)
            {
                ProcessedPaths.Add(lib.Name);
                FirstPassContent(lib.Name, lib.Content, astBuilder);
            }
            foreach (var lib in LibraryFiles)
            {
                if (ProcessedPaths.Contains(lib)) continue;
                ProcessedPaths.Add(lib);
                FirstPass(lib, astBuilder);
            }

            FirstPass(filePath, astBuilder);
            SecondPass(astBuilder);
            return (astBuilder.Program, astBuilder.CompileMessages);
        }

        // To deal with possibly recursive include statements - we don't reprocess any files in this list
        private List<string> ProcessedPaths { get; } = new List<string>();

        // First Pass
        // WARNING: Recursive
        private void FirstPass(string filePath, AstBuilder astBuilder)
        {
            FirstPassContent(filePath, FileReader.ReadAllText(filePath), astBuilder);
        }

        private void FirstPassContent(string filePath, string fileContent, AstBuilder astBuilder)
        {
            FileScanner fileScanner = new FileScanner();
            List<Line> lines = fileScanner.ReadLines(filePath, fileContent);

            foreach (Line line in lines)
            {
                astBuilder.CurrentLine = line; // For error handling - when an error is found, we can use this to not have to pass loads of trace info.

                if (line.Command == "include" || line.Command == "import" || line.Command == "using")
                {
                    // Special logic applies for includes so that they can be recursive.  Other commands can be plugin-like things.

                    string relPath = line.Blocks.FirstOrDefault();
                    if (relPath == null)
                    {
                        astBuilder.AddError(StandardMessages.IncludeMustSpecifyPath(line));
                    }
                    else
                    {
                        string absPath = FileReader.BuildAbsPath(filePath, relPath);
                        if (absPath == null)
                        {
                            astBuilder.AddError(StandardMessages.IncludeFileNotFound(line));
                        }
                        else
                        {
                            if (ProcessedPaths.Contains(absPath))
                            {
                                // Already included - possible circular reference
                            }
                            else
                            {
                                ProcessedPaths.Add(absPath);
                                FirstPass(absPath, astBuilder);
                            }
                        }
                    }
                }
                else
                {
                    var lineParser = OrderedLineParsers.FirstOrDefault(x => x.IsMatch(line));
                    if (lineParser == null)
                    {
                        astBuilder.AddError(StandardMessages.NoParserFound(line));
                    }
                    else
                    {
                        lineParser.Parse(astBuilder, line);
                    }
                }
            }

        }

        private void SecondPass(AstBuilder astBuilder)
        {
            // First pass identifies function calls,
            // but since functions may be declared AFTER they're used, we can't determine if they're valid until all files are fully read.
            // So second pass just goes over what is in the builder and verifies anything that needed the full context to determine validity.

            FunctionPatchup fp = new FunctionPatchup();
            fp.Parse(astBuilder);
        }


    }


}
