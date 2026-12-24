using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Game.App
{
    /// <summary>
    /// Writes a file so that a crash at any moment leaves at least one whole copy, and finds the best copy again.
    /// Beside the file there is always the one before it, .bak, and for a moment the next one, .tmp. Uses no Unity types.
    /// </summary>
    public static class SafeFile
    {
        private const string Next = ".tmp", Before = ".bak";

        public static void Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            // First the whole new file, down to the disk itself. Until then nothing old is touched.
            using (var file = new FileStream(path + Next, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var bytes = new UTF8Encoding(false).GetBytes(text);
                file.Write(bytes, 0, bytes.Length);
                file.Flush(true);
            }
            if (File.Exists(path))
            {
                File.Delete(path + Before);
                File.Move(path, path + Before);
            }
            File.Move(path + Next, path);
        }

        /// <summary>
        /// Every copy that exists, the best first. If the file itself is missing or damaged, the writing was interrupted:
        /// then the next one is whole, and if not, the one before it is.
        /// </summary>
        public static IReadOnlyList<string> Copies(string path) => new[] { path, path + Next, path + Before }.Where(File.Exists).ToList();

        public static void Delete(string path)
        {
            // The file itself goes last. If this is interrupted, the game is still there, and no older copy can come back in its place.
            File.Delete(path + Before);
            File.Delete(path + Next);
            File.Delete(path);
        }
    }
}
