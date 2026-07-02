using System.IO;

namespace Xandevelop.Wigwam.Compiler
{
    public interface IFileReader
    {
        string ReadAllText(string path);
        bool FileExists(string path);
        string BuildAbsPath(string originAbsPath, string relPath);
    }
    public class FileReader : IFileReader
    {
        public virtual string ReadAllText(string path) => System.IO.File.ReadAllText(path);

        public virtual bool FileExists(string path) => System.IO.File.Exists(path);
        
        public virtual string BuildAbsPath(string originAbsPath, string relPath)
        {
            // If relpath is already absolute, just return it
            if (FileExists(relPath))
            {
                return relPath;
            }
            else
            {
                string originDir = new FileInfo(originAbsPath).DirectoryName;

                // Scripts may use either separator; normalise to the platform's so that path
                // comparison (for include-once tracking) and file access work on Windows and unix alike.
                relPath = relPath.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
                var result = Path.GetFullPath(Path.Combine(originDir, relPath));

                if (FileExists(result)) return result;
                else return null;
            }
        }
    }
}
