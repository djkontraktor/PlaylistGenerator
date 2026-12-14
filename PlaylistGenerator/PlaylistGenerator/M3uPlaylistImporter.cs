using System.Text;

namespace PlaylistGenerator
{
    public static class M3uPlaylistImporter
    {

        #region Public Members

        public static List<Track> SelectAndLoadPlaylist(string playlistFilePath, string startDirectory, string destinationMusicRootPath, string localMusicRootPath, out string playlistName)
        {
            if (string.IsNullOrEmpty(playlistFilePath))
            {
                playlistName = string.Empty;
                return new List<Track>();
            }

            playlistName = Path.GetFileNameWithoutExtension(playlistFilePath);
            return LoadPlaylist(playlistFilePath, destinationMusicRootPath, localMusicRootPath).GetAwaiter().GetResult();
        }

        public static async Task<List<Track>> LoadPlaylist(string playlistPath, string destinationMusicRootPath, string localMusicRootPath)
        {
            List<Track> tracks = new List<Track>();

            if (!IsValidPlaylistFile(playlistPath))
            {
                return tracks;
            }

            try
            {
                string fullPlaylistPath = Path.GetFullPath(playlistPath);
                string playlistDirectory = Path.GetDirectoryName(fullPlaylistPath);
                string[] lines = ReadPlaylistLines(fullPlaylistPath);

                foreach (string originalLine in lines)
                {
                    string line = originalLine == null ? string.Empty : originalLine.Trim();

                    if (line.Length == 0)
                    {
                        continue;
                    }

                    // Ignore #EXTM3U, #EXTINF, and all other M3U directives.
                    if (line.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    string trackPath = ResolveTrackPath(line, playlistDirectory, destinationMusicRootPath, localMusicRootPath);

                    if (string.IsNullOrEmpty(trackPath) || !File.Exists(trackPath))
                    {
                        continue;
                    }

                    try
                    {
                        using (TagLib.File mediaFile = TagLib.File.Create(trackPath))
                        {
                            Track track = await Track.FromFile(trackPath, mediaFile);

                            if (track != null)
                            {
                                tracks.Add(track);
                            }
                        }
                    }
                    catch
                    {
                        // Skip files that TagLib# cannot read.
                    }
                }
            }
            catch
            {
                // Invalid or unreadable playlist.
                return new List<Track>();
            }

            return tracks;
        }

        #endregion

        #region Private Members

        private static bool IsValidPlaylistFile(string playlistPath)
        {
            if (string.IsNullOrWhiteSpace(playlistPath) || !File.Exists(playlistPath))
            {
                return false;
            }

            string extension = Path.GetExtension(playlistPath);
            return Globals.SupportedPlaylistExtensions.Contains(extension);
        }

        private static string[] ReadPlaylistLines(string playlistPath)
        {
            byte[] bytes = File.ReadAllBytes(playlistPath);
            string content;

            try
            {
                // M3U8 is UTF-8. A leading UTF-8 BOM is tolerated.
                content = new UTF8Encoding(false, true).GetString(bytes);
            }
            catch (DecoderFallbackException)
            {
                // Older M3U files may use the active Windows ANSI code page.
                content = Encoding.Default.GetString(bytes);
            }

            if (content.Length > 0 && content[0] == '\uFEFF')
            {
                content = content.Substring(1);
            }

            return content.Replace("\r\n", "\n").Replace('\r', '\n').Split(new[] { '\n' });
        }

        private static string ResolveTrackPath(string playlistEntry, string playlistDirectory, string destinationMusicRootPath, string localMusicRootPath)
        {
            if (string.IsNullOrWhiteSpace(playlistEntry))
            {
                return string.Empty;
            }

            string entry = playlistEntry.Trim();

            try
            {
                Uri uri;

                if (Uri.TryCreate(entry, UriKind.Absolute, out uri))
                {
                    if (uri.IsFile)
                    {
                        return Path.GetFullPath(uri.LocalPath);
                    }

                    if (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
                    {
                        return ConvertRemoteUrlToLocalPath(entry, destinationMusicRootPath, localMusicRootPath);
                    }
                }

                // Decode ordinary local or relative playlist paths.
                entry = Uri.UnescapeDataString(entry);
                entry = entry.Replace('/', Path.DirectorySeparatorChar);

                if (Path.IsPathRooted(entry))
                {
                    return Path.GetFullPath(entry);
                }

                if (string.IsNullOrWhiteSpace(playlistDirectory))
                {
                    return string.Empty;
                }

                return Path.GetFullPath(Path.Combine(playlistDirectory, entry));
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string ConvertRemoteUrlToLocalPath(string trackUrl, string remoteMusicRoot, string localMusicRoot)
        {
            if (string.IsNullOrWhiteSpace(trackUrl) ||
                string.IsNullOrWhiteSpace(remoteMusicRoot) ||
                string.IsNullOrWhiteSpace(localMusicRoot))
            {
                return string.Empty;
            }

            try
            {
                Uri trackUri;
                Uri remoteRootUri;

                if (!Uri.TryCreate(trackUrl, UriKind.Absolute, out trackUri))
                {
                    return string.Empty;
                }

                string normalizedRemoteRoot = remoteMusicRoot.TrimEnd('/') + "/";

                if (!Uri.TryCreate(normalizedRemoteRoot, UriKind.Absolute, out remoteRootUri))
                {
                    return string.Empty;
                }

                // Ensure the scheme, host, and port all match.
                if (!string.Equals(trackUri.Scheme, remoteRootUri.Scheme, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(trackUri.Host, remoteRootUri.Host, StringComparison.OrdinalIgnoreCase) ||
                    trackUri.Port != remoteRootUri.Port)
                {
                    return string.Empty;
                }

                string remoteRootPath = remoteRootUri.AbsolutePath.TrimEnd('/') + "/";

                string trackPath = trackUri.AbsolutePath;

                if (!trackPath.StartsWith(remoteRootPath, StringComparison.OrdinalIgnoreCase))
                {
                    return string.Empty;
                }

                string relativeUrlPath = trackPath.Substring(remoteRootPath.Length);

                string relativeLocalPath = Uri.UnescapeDataString(relativeUrlPath).Replace('/', Path.DirectorySeparatorChar);

                // Prevent a malformed URL from escaping the configured music root.
                relativeLocalPath = relativeLocalPath.TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

                string fullLocalRoot = Path.GetFullPath(localMusicRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

                string fullLocalPath = Path.GetFullPath(Path.Combine(fullLocalRoot, relativeLocalPath));

                string requiredPrefix = fullLocalRoot + Path.DirectorySeparatorChar;

                if (!fullLocalPath.StartsWith(requiredPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    return string.Empty;
                }

                return fullLocalPath;
            }
            catch
            {
                return string.Empty;
            }
        }

        #endregion

    }
}
