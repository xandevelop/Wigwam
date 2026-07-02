using System;
using System.Collections.Generic;
using System.Linq;

namespace Xandevelop.Wigwam.Compiler.Scanners
{
    public class FileScanner
    {
        // Read file lines, remove whitespace, remove comments, work out what bits are commands and what bits aren't.
        public List<Line> ReadLines(string sourceFileName, string fileContent)
        {
            var lineStrings = fileContent.Split('\n').ToList();

            List<Line> result = new List<Line>();
            int lineNumber = 1;
            foreach (var line in lineStrings)
            {
                Line curLine = new Line
                {
                    SourceFile = sourceFileName,
                    SourceLine = line.Trim(),
                    SourceLineNumber = lineNumber
                };

                string lineTrimmed = line.Trim();

                if (!String.IsNullOrEmpty(lineTrimmed) && !lineTrimmed.StartsWith("#"))
                {
                    // Split code from trailing comment at the first unescaped '#' ("\#" is a literal '#')
                    string lineWithoutComment = lineTrimmed;
                    int commentIx = IndexOfUnescapedHash(lineTrimmed);
                    if (commentIx >= 0)
                    {
                        lineWithoutComment = lineTrimmed.Substring(0, commentIx);
                        curLine.CommentBlock = lineTrimmed.Substring(commentIx + 1).Trim();
                    }
                    lineWithoutComment = lineWithoutComment.Replace("\\#", "#").TrimEnd();
                    curLine.LineWithoutComment = lineWithoutComment;

                    var partsWithoutComment = lineWithoutComment.Split('|').Select(x => x.Trim()).ToList();
                    curLine.Command = partsWithoutComment.First();
                    curLine.Blocks = partsWithoutComment.Skip(1).ToList();

                    result.Add(curLine);
                }

                lineNumber++;
            }

            return result;
        }

        private static int IndexOfUnescapedHash(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '#' && (i == 0 || s[i - 1] != '\\')) return i;
            }
            return -1;
        }
    }
}
