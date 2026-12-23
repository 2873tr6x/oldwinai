using System.Threading.Tasks;
using System.Threading;
using System.Net.Http;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System;
using System.Text.RegularExpressions;

namespace OldWinAI
{

    public static class Paths
    {
        static readonly StringComparison Ignore = StringComparison.OrdinalIgnoreCase;
        public static bool Overlap(string a, string b) =>
            (a + "\\").StartsWith(b + "\\", Ignore) || (b + "\\").StartsWith(a + "\\", Ignore);

        public static string Root(string input)
        {
            if (!Regex.IsMatch(input, @"^[A-Za-z]:\\")) throw new IOException(input);
            var path = Path.GetFullPath(input).TrimEnd('\\');
            if (path.Length <= 3 || !path.Equals(input.TrimEnd('\\'), Ignore) ||
                path.Substring(3).Split('\\').Any(Invalid) ||
                Overlap(path, AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\')) ||
                (Settings.Home + "\\").StartsWith(path + "\\", Ignore))
                throw new IOException(input);
            for (var dir = new DirectoryInfo(path); dir != null; dir = dir.Parent) RejectLink(dir.FullName);
            return path;
        }

        static bool Invalid(string part) => part.Length == 0 || part.EndsWith(".") || part.EndsWith(" ") ||
            part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            Regex.IsMatch(part, @"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)", RegexOptions.IgnoreCase);

        static void RejectLink(string path)
        {
            try
            {
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) throw new IOException(path);
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }

        static string[] Parts(string relative)
        {
            var parts = relative.Replace('/', '\\').Split('\\');
            if (parts.Any(Invalid)) throw new InvalidDataException(relative);
            return parts;
        }

        internal static string Normalize(string relative) => string.Join("\\", Parts(relative));

        public static string FileIn(string root, string relative)
        {
            var parts = Parts(relative);
            var result = root;
            foreach (var part in parts)
            {
                result = Path.Combine(result, part);
                RejectLink(result);
            }
            return result;
        }
    }

}
