using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xandevelop.Wigwam.Compiler;
using Xandevelop.Wigwam.OutputTargets;

namespace Xandevelop.Wigwam.Outputs
{
    // The wigwam cross-compiler command line.
    //
    //   wigwam <script.stpp> [--target <name>]... [--out <directory>] [--lib <library.stpp>]...
    //
    // Targets are pluggable: each output target renders commands through the "emit" translations
    // declared in the script's own libraries, so the tool has no knowledge of any command.
    class Program
    {
        static int Main(string[] args)
        {
            string inputFile = null;
            var targetNames = new List<string>();
            var libraryFiles = new List<string>();
            string outDir = null;

            #region Parse arguments
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--target":
                    case "-t":
                        if (i + 1 >= args.Length) return Usage("--target requires a value");
                        targetNames.Add(args[++i]);
                        break;
                    case "--lib":
                    case "-l":
                        if (i + 1 >= args.Length) return Usage("--lib requires a value");
                        libraryFiles.Add(args[++i]);
                        break;
                    case "--out":
                    case "-o":
                        if (i + 1 >= args.Length) return Usage("--out requires a value");
                        outDir = args[++i];
                        break;
                    case "--help":
                    case "-h":
                        return Usage(null);
                    default:
                        if (inputFile != null) return Usage($"Unexpected argument '{args[i]}'");
                        inputFile = args[i];
                        break;
                }
            }

            if (inputFile == null) return Usage("No input file specified");
            if (!File.Exists(inputFile)) return Usage($"Input file not found: {inputFile}");
            if (targetNames.Count == 0) targetNames.Add("english");
            #endregion

            // Compile the script (plus any libraries) to the AST
            var compiler = Compiler.Compiler.DefaultCompiler();
            foreach (var lib in libraryFiles)
            {
                if (!File.Exists(lib)) return Usage($"Library file not found: {lib}");
                compiler.AddLibraryFile(Path.GetFullPath(lib));
            }

            var (ast, compileMessages) = compiler.Compile(Path.GetFullPath(inputFile));

            bool anyErrors = ReportMessages(compileMessages);
            if (anyErrors)
            {
                Console.Error.WriteLine("Compile failed.");
                return 1;
            }

            // Cross-compile to each requested target
            foreach (var targetName in targetNames)
            {
                var target = FindTarget(targetName);
                if (target == null)
                {
                    Console.Error.WriteLine($"Unknown target '{targetName}'.  Known targets: {string.Join(", ", KnownTargets().Select(x => x.Name))}");
                    return 1;
                }

                var result = target.Emit(ast);
                if (ReportMessages(result.Messages))
                {
                    Console.Error.WriteLine($"Emit failed for target '{target.Name}'.");
                    return 1;
                }

                if (outDir == null)
                {
                    Console.WriteLine($"===== {target.Name} =====");
                    Console.WriteLine(result.Output);
                }
                else
                {
                    Directory.CreateDirectory(outDir);
                    string fileName = Path.GetFileNameWithoutExtension(inputFile) + "." + SafeName(target.Name) + target.FileExtension;
                    string outPath = Path.Combine(outDir, fileName);
                    File.WriteAllText(outPath, result.Output);
                    Console.WriteLine($"{target.Name} -> {outPath}");
                }
            }

            return 0;
        }

        static IEnumerable<TargetBase> KnownTargets()
        {
            yield return new EnglishTarget();
            yield return new CSharpSeleniumTarget();
            yield return new TypeScriptPlaywrightTarget();
            yield return new SeleneseSideTarget();
        }

        static TargetBase FindTarget(string name)
        {
            var aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "csharp", "selenium-csharp" },
                { "selenium", "selenium-csharp" },
                { "typescript", "playwright-typescript" },
                { "playwright", "playwright-typescript" },
                { "side", "selenese" },
            };
            if (aliases.TryGetValue(name, out var canonical)) name = canonical;
            return KnownTargets().FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        static bool ReportMessages(IEnumerable<CompileMessage> messages)
        {
            bool anyErrors = false;
            foreach (var m in messages)
            {
                Console.Error.WriteLine($"{m.MessageType}: {m.Text}");
                if (m.SourceFile != null) Console.Error.WriteLine($"    at {m.SourceFile} line {m.SourceLineNumber}: {m.SourceLine}");
                if (m.MessageType == CompileMessageType.Error) anyErrors = true;
            }
            return anyErrors;
        }

        static string SafeName(string s) => string.Concat(s.Select(c => char.IsLetterOrDigit(c) || c == '-' ? c : '-'));

        static int Usage(string error)
        {
            if (error != null) Console.Error.WriteLine("Error: " + error);
            Console.WriteLine(@"Wigwam cross-compiler

Usage:
  wigwam <script.stpp> [options]

Options:
  --target, -t <name>   Output target (repeatable).  Default: english.
                        Built in: english, selenium-csharp, playwright-typescript, selenese
  --lib, -l <file>      Library file compiled before the script (repeatable).
                        Alternatively use 'include | path' inside the script.
  --out, -o <dir>       Write generated files to this directory instead of stdout.
  --help, -h            Show this help.

Examples:
  wigwam Examples/Login/LoginTests.stpp --target english
  wigwam Examples/Login/LoginTests.stpp -t selenium-csharp -t playwright-typescript -o build");
            return error == null ? 0 : 2;
        }
    }
}
