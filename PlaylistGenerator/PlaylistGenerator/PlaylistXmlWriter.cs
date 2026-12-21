using System.Xml.Linq;

namespace PlaylistGenerator
{
    public static class PlaylistXmlWriter
    {

        #region Public Members

        public static void Write(string xmlFilePath, string musicRootPath, PlaylistCollection playlists)
        {
            if (string.IsNullOrWhiteSpace(xmlFilePath))
            {
                throw new ArgumentException("The XML file path cannot be null or empty.", nameof(xmlFilePath));
            }

            if (string.IsNullOrWhiteSpace(musicRootPath))
            {
                throw new ArgumentException("The music root path cannot be null or empty.", nameof(musicRootPath));
            }

            ArgumentNullException.ThrowIfNull(playlists);

            XElement root = new XElement("directories");

            // Collect all unique directory names.
            HashSet<string> directories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (Autoplaylist playlist in playlists.Autoplaylists)
            {
                directories.Add(playlist.RelativePath);
            }

            foreach (Manualplaylist playlist in playlists.Manualplaylists)
            {
                directories.Add(playlist.RelativePath);
            }

            // Write directories alphabetically.
            foreach (string directory in directories.OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
            {
                XElement directoryElement = new XElement("directory", new XElement("name", directory));

                // Add autoplaylists.
                List<Autoplaylist> autoplaylists = playlists.Autoplaylists
                        .Where(p => string.Equals(p.RelativePath, directory, StringComparison.OrdinalIgnoreCase))
                        .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                        .ToList();

                if (autoplaylists.Count > 0)
                {
                    directoryElement.Add(WriteAutoplaylists(autoplaylists));
                }

                // Add manual playlists.
                List<Manualplaylist> manualplaylists = playlists.Manualplaylists
                        .Where(p => string.Equals(p.RelativePath, directory, StringComparison.OrdinalIgnoreCase))
                        .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                        .ToList();

                if (manualplaylists.Count > 0)
                {
                    directoryElement.Add(WriteManualplaylists( manualplaylists, musicRootPath));
                }

                root.Add(directoryElement);
            }

            XDocument document = new XDocument(new XDeclaration("1.0", "utf-8", null), root);

            string fullPath = Path.GetFullPath(xmlFilePath);

            string? parentDirectory = Path.GetDirectoryName(fullPath);

            if (!string.IsNullOrEmpty(parentDirectory))
            {
                Directory.CreateDirectory(parentDirectory);
            }

            document.Save(fullPath);
        }

        #endregion

        #region Private Members

        private static XElement WriteAutoplaylists(IEnumerable<Autoplaylist> playlists)
        {
            XElement section = new XElement("autoPlaylists");

            foreach (Autoplaylist playlist in playlists)
            {
                XElement element = new XElement("autoPlaylist",
                    new XElement("name", playlist.Name),
                    new XElement("filterExpression", playlist.FilterExpression));

                section.Add(element);
            }

            return section;
        }

        private static XElement WriteManualplaylists(IEnumerable<Manualplaylist> playlists, string musicRootPath)
        {
            XElement section = new XElement("manualPlaylists");

            string fullMusicRoot = Path.GetFullPath(musicRootPath);

            foreach (Manualplaylist playlist in playlists)
            {
                XElement tracklistElement = new XElement("tracklist");

                foreach (string trackPath in playlist.Tracklist)
                {
                    string fullTrackPath = Path.GetFullPath(trackPath, fullMusicRoot);
                    string relativePath = Path.GetRelativePath(fullMusicRoot, fullTrackPath);

                    tracklistElement.Add(new XElement("track", relativePath));
                }

                XElement element = new XElement("manualPlaylist", new XElement("name", playlist.Name), tracklistElement);

                section.Add(element);
            }

            return section;
        }

        #endregion

    }
}
