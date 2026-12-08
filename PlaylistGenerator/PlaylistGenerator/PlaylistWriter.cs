using System.Text;

namespace PlaylistGenerator
{
    public static class PlaylistWriter
    {

        #region Public Members

        public static async Task<string> WriteM3U8PlaylistFile(List<Track> trackList, string playlistName, string outputPath, string sourceMusicRootPath, string destinationMusicRootPath, bool unixPathFormat)
        {
            string fileName = MakeSafeFileName(playlistName) + ".m3u8";
            string fullOutputPath = Path.Combine(outputPath, fileName);
            await WriteM3U8File(sourceMusicRootPath, destinationMusicRootPath, fullOutputPath, trackList, unixPathFormat);
            return fullOutputPath;
        }

        #endregion

        #region Private Members

        private static async Task WriteM3U8File(string sourceMusicRootPath, string destinationMusicRootPath, string outputPath, IList<Track> trackList, bool unixPathFormat)
        {
            string tempPath = outputPath + ".tmp";
            UTF8Encoding utf8WithoutBom = new UTF8Encoding(false);

            using (StreamWriter writer = new StreamWriter(tempPath, false, utf8WithoutBom))
            {
                await writer.WriteLineAsync("#EXTM3U");

                foreach (Track track in trackList)
                {
                    if (unixPathFormat)
                    {
                        await writer.WriteLineAsync(ToUnixUrl(sourceMusicRootPath, destinationMusicRootPath, track.LocalPath));
                    }
                    else
                    {
                        await writer.WriteLineAsync(ToDosUrl(sourceMusicRootPath, destinationMusicRootPath, track.LocalPath));
                    }
                }
            }

            if (System.IO.File.Exists(outputPath))
            {
                System.IO.File.Delete(outputPath);
            }

            System.IO.File.Move(tempPath, outputPath);
        }

        private static string ToUnixUrl(string sourceMusicRootPath, string unixMusicRootPath, string sourceMusicTrackPath)
        {
            string fullRoot = Path.GetFullPath(sourceMusicRootPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string fullPath = Path.GetFullPath(sourceMusicTrackPath);
            string prefix = fullRoot + Path.DirectorySeparatorChar;

            if (!fullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("File is outside the music root: " + sourceMusicTrackPath);
            }

            string relative = fullPath.Substring(prefix.Length);
            string[] segments = relative.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
            return unixMusicRootPath.TrimEnd('/') + "/" + string.Join("/", segments.Select(Uri.EscapeDataString));
        }

        private static string ToDosUrl(string sourceMusicRootPath, string dosMusicRootPath, string sourceMusicTrackPath)
        {
            if (string.IsNullOrWhiteSpace(sourceMusicRootPath))
            {
                throw new ArgumentException("The source music root path cannot be null or empty.", nameof(sourceMusicRootPath));
            }

            if (string.IsNullOrWhiteSpace(dosMusicRootPath))
            {
                throw new ArgumentException("The DOS music root path cannot be null or empty.", nameof(dosMusicRootPath));
            }

            if (string.IsNullOrWhiteSpace(sourceMusicTrackPath))
            {
                throw new ArgumentException("The track's path path cannot be null or empty.", nameof(sourceMusicTrackPath));
            }

            string fullSourceRoot = Path.GetFullPath(sourceMusicRootPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            string fullLocalPath = Path.GetFullPath(sourceMusicTrackPath);

            string sourcePrefix = fullSourceRoot + Path.DirectorySeparatorChar;

            if (!fullLocalPath.StartsWith(sourcePrefix, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("File is outside the music root: " + sourceMusicTrackPath);
            }

            string relativePath = fullLocalPath.Substring(sourcePrefix.Length);

            string fullWindowsRoot = Path.GetFullPath(dosMusicRootPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            return Path.Combine(fullWindowsRoot, relativePath);
        }

        private static string MakeSafeFileName(string fileName)
        {
            HashSet<char> invalid = new HashSet<char>(Path.GetInvalidFileNameChars());
            StringBuilder builder = new StringBuilder(fileName.Length);

            foreach (char c in fileName)
            {
                if (c == '/' || c == '\\')
                {
                    builder.Append(" - ");
                }
                else if (invalid.Contains(c))
                {
                    builder.Append('_');
                }
                else
                {
                    builder.Append(c);
                }
            }

            string result = builder.ToString().Trim().TrimEnd('.');
            return result.Length == 0 ? "Playlist" : result;
        }

        #endregion

    }
}
