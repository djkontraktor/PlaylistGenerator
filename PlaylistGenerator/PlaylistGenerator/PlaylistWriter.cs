using System.Text;

namespace PlaylistGenerator
{
    public static class PlaylistWriter
    {

        #region Public Members

        public static async Task<string> WriteM3U8AutoPlaylistFile(List<Track> trackList, string playlistName, string outputPath, string musicRootPath, string serverUri, bool useUnixFormat)
        {
            string fileName = MakeSafeFileName(playlistName) + ".m3u8";
            string fullOutputPath = Path.Combine(outputPath, fileName);
            await WriteM3U8File(musicRootPath, serverUri, fullOutputPath, trackList, useUnixFormat);
            return fullOutputPath;
        }

        public static async Task<string> WriteM3U8ManualPlaylistFile(Manualplaylist playlist, string outputPath, string musicRootPath, string serverUri, bool useUnixFormat)
        {
            string fileName = MakeSafeFileName(playlist.Name) + ".m3u8";
            string fullOutputPath = Path.Combine(outputPath, fileName);
            await WriteM3U8File(musicRootPath, serverUri, fullOutputPath, playlist.Tracklist, useUnixFormat);
            return fullOutputPath;
        }

        #endregion

        #region Private Members

        private static async Task WriteM3U8File(string musicRootPath, string serverUri, string outputPath, List<string> trackPaths, bool useUnixFormat)
        {
            string tempPath = outputPath + ".tmp";
            UTF8Encoding utf8WithoutBom = new UTF8Encoding(false);

            using (StreamWriter writer = new StreamWriter(tempPath, false, utf8WithoutBom))
            {
                await writer.WriteLineAsync("#EXTM3U");

                foreach (string trackPath in trackPaths)
                {
                    if (useUnixFormat)
                    {
                        await writer.WriteLineAsync(ToUnixUrl(musicRootPath, serverUri, trackPath));
                    }
                    else
                    {
                        await writer.WriteLineAsync(ToDosUrl(musicRootPath, serverUri, trackPath));
                    }
                }
            }

            if (System.IO.File.Exists(outputPath))
            {
                System.IO.File.Delete(outputPath);
            }

            System.IO.File.Move(tempPath, outputPath);
        }

        private static async Task WriteM3U8File(string musicRootPath, string serverUri, string outputPath, IList<Track> trackList, bool useUnixFormat)
        {
            string tempPath = outputPath + ".tmp";
            UTF8Encoding utf8WithoutBom = new UTF8Encoding(false);

            using (StreamWriter writer = new StreamWriter(tempPath, false, utf8WithoutBom))
            {
                await writer.WriteLineAsync("#EXTM3U");

                foreach (Track track in trackList)
                {
                    if (useUnixFormat)
                    {
                        await writer.WriteLineAsync(ToUnixUrl(musicRootPath, serverUri, track.LocalPath));
                    }
                    else
                    {
                        await writer.WriteLineAsync(ToDosUrl(musicRootPath, serverUri, track.LocalPath));
                    }
                }
            }

            if (System.IO.File.Exists(outputPath))
            {
                System.IO.File.Delete(outputPath);
            }

            System.IO.File.Move(tempPath, outputPath);
        }

        private static string ToUnixUrl(string localMusicRootPath, string unixMusicRootPath, string localMusicTrackPath)
        {
            string fullRoot = Path.GetFullPath(localMusicRootPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string fullPath = Path.GetFullPath(localMusicTrackPath);
            string prefix = fullRoot + Path.DirectorySeparatorChar;

            if (!fullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("File is outside the music root: " + localMusicTrackPath);
            }

            string relative = fullPath.Substring(prefix.Length);
            string[] segments = relative.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
            return unixMusicRootPath.TrimEnd('/') + "/" + string.Join("/", segments.Select(Uri.EscapeDataString));
        }

        private static string ToDosUrl(string localMusicRootPath, string dosMusicRootPath, string localMusicTrackPath)
        {
            if (string.IsNullOrWhiteSpace(localMusicRootPath))
            {
                throw new ArgumentException("The local music root path cannot be null or empty.", nameof(localMusicRootPath));
            }

            if (string.IsNullOrWhiteSpace(dosMusicRootPath))
            {
                throw new ArgumentException("The DOS music root path cannot be null or empty.", nameof(dosMusicRootPath));
            }

            if (string.IsNullOrWhiteSpace(localMusicTrackPath))
            {
                throw new ArgumentException("The track's path path cannot be null or empty.", nameof(localMusicTrackPath));
            }

            string fullSourceRoot = Path.GetFullPath(localMusicRootPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            string fullLocalPath = Path.GetFullPath(localMusicTrackPath);

            string sourcePrefix = fullSourceRoot + Path.DirectorySeparatorChar;

            if (!fullLocalPath.StartsWith(sourcePrefix, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("File is outside the music root: " + localMusicTrackPath);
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
