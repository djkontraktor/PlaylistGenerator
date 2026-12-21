using System.Text;

namespace PlaylistGenerator
{
    public static class PlaylistWriter
    {

        #region Public Members

        public static void WritePlaylistCollection(ProgramOptions options, PlaylistCollection allPlaylists, List<Track> library)
        {
            Node expression;
            List<Track> playlist;
            string outputPath;

            List<Autoplaylist> autoplaylists = new List<Autoplaylist>(allPlaylists.Autoplaylists);
            List<Manualplaylist> manualplaylists = new List<Manualplaylist>(allPlaylists.Manualplaylists);

            int totalPoints = autoplaylists.Count + manualplaylists.Count;
            int thisPoint = 1;

            foreach (Autoplaylist autoPlaylist in autoplaylists)
            {
                expression = new QueryParser(autoPlaylist.FilterExpression).Parse();

                playlist = library
                    .Where(t => expression.Evaluate(t))
                    .OrderBy(t => t.Artist, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(t => t.Album, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(t => t.DiscNumber)
                    .ThenBy(t => t.TrackNumber)
                    .ThenBy(t => t.Title, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(t => t.Path, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                string playlistSavePath = Path.Combine(options.PlaylistSavePath, autoPlaylist.RelativePath);

                if (!Directory.Exists(playlistSavePath))
                {
                    Directory.CreateDirectory(playlistSavePath);
                }

                outputPath = WriteM3U8AutoPlaylistFile(playlist, autoPlaylist.Name, playlistSavePath, options.LocalMusicRootPath, options.ServerUri, options.UseUnixFormat);

                thisPoint++;
            }

            foreach (Manualplaylist manualPlaylist in manualplaylists)
            {
                string playlistSavePath = Path.Combine(options.PlaylistSavePath, manualPlaylist.RelativePath);

                if (!Directory.Exists(playlistSavePath))
                {
                    Directory.CreateDirectory(playlistSavePath);
                }

                outputPath = WriteM3U8ManualPlaylistFile(manualPlaylist, playlistSavePath, options.LocalMusicRootPath, options.ServerUri, options.UseUnixFormat);

                thisPoint++;
            }
        }

        #endregion

        #region Private Members

        private static string WriteM3U8AutoPlaylistFile(List<Track> trackList, string playlistName, string outputPath, string musicRootPath, string serverUri, bool useUnixFormat)
        {
            string fileName = MakeSafeFileName(playlistName) + ".m3u8";
            string fullOutputPath = Path.Combine(outputPath, fileName);
            WriteM3U8File(musicRootPath, serverUri, fullOutputPath, trackList, useUnixFormat);
            return fullOutputPath;
        }

        private static string WriteM3U8ManualPlaylistFile(Manualplaylist playlist, string outputPath, string musicRootPath, string serverUri, bool useUnixFormat)
        {
            string fileName = MakeSafeFileName(playlist.Name) + ".m3u8";
            string fullOutputPath = Path.Combine(outputPath, fileName);
            WriteM3U8File(musicRootPath, serverUri, fullOutputPath, playlist.Tracklist, useUnixFormat);
            return fullOutputPath;
        }

        private static void WriteM3U8File(string musicRootPath, string serverUri, string outputPath, List<string> trackPaths, bool useUnixFormat)
        {
            string tempPath = outputPath + ".tmp";
            UTF8Encoding utf8WithoutBom = new UTF8Encoding(false);

            using (StreamWriter writer = new StreamWriter(tempPath, false, utf8WithoutBom))
            {
                writer.WriteLine("#EXTM3U");

                foreach (string trackPath in trackPaths)
                {
                    if (useUnixFormat)
                    {
                        writer.WriteLine(ToUnixUrl(musicRootPath, serverUri, trackPath));
                    }
                    else
                    {
                        writer.WriteLine(ToDosUrl(musicRootPath, serverUri, trackPath));
                    }
                }
            }

            if (System.IO.File.Exists(outputPath))
            {
                System.IO.File.Delete(outputPath);
            }

            System.IO.File.Move(tempPath, outputPath);
        }

        private static void WriteM3U8File(string musicRootPath, string serverUri, string outputPath, IList<Track> trackList, bool useUnixFormat)
        {
            string tempPath = outputPath + ".tmp";
            UTF8Encoding utf8WithoutBom = new UTF8Encoding(false);

            using (StreamWriter writer = new StreamWriter(tempPath, false, utf8WithoutBom))
            {
                writer.WriteLine("#EXTM3U");

                foreach (Track track in trackList)
                {
                    if (useUnixFormat)
                    {
                        writer.WriteLine(ToUnixUrl(musicRootPath, serverUri, track.Path));
                    }
                    else
                    {
                        writer.WriteLine(ToDosUrl(musicRootPath, serverUri, track.Path));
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

            string rel = Path.TrimEndingDirectorySeparator(Path.GetFullPath(localMusicTrackPath));
            string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(localMusicRootPath));

            string fullPath = Path.GetFullPath(localMusicTrackPath);

            if (!rel.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                fullPath = Path.GetFullPath(Path.Combine(localMusicRootPath, localMusicTrackPath));
            }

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
