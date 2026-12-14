using System.Xml;
using System.Xml.Linq;

namespace PlaylistGenerator
{
    public static class XmlReader
    {

        #region Public Members

        public static async Task<PlaylistCollection> Parse(string xmlFilePath, string musicRootPath, string playlistOutputPath)
        {
            IEnumerable<XElement> playlistDirs = LoadXml(xmlFilePath);

            List<Autoplaylist> allAutoplaylists = new List<Autoplaylist>();
            List<Manualplaylist> allManualplaylists = new List<Manualplaylist>();

            foreach (XElement dir in playlistDirs)
            {
                string dirName = dir.Element("name").Value;
                string newDirPath = Path.Combine(playlistOutputPath, dirName);

                try
                {
                    if (!Directory.Exists(newDirPath))
                    {
                        Directory.CreateDirectory(newDirPath);
                    }
                }
                catch (Exception ex)
                {

                }
                

                List<Autoplaylist> thisAutoplaylists = ParseAutoplaylists(dir, dirName);
                List<Manualplaylist> thisManualplaylists = ParseManualplaylists(dir, musicRootPath, dirName);

                allAutoplaylists.AddRange(thisAutoplaylists);
                allManualplaylists.AddRange(thisManualplaylists);
            }

            return new PlaylistCollection(allAutoplaylists, allManualplaylists);
        }

        #endregion

        #region Private Members

        private static IEnumerable<XElement> LoadXml(string xmlFilePath)
        {
            if (string.IsNullOrWhiteSpace(xmlFilePath))
            {
                throw new ArgumentException("The XML file path cannot be null or empty.", nameof(xmlFilePath));
            }

            string fullXmlPath = Path.GetFullPath(xmlFilePath);

            if (!File.Exists(fullXmlPath))
            {
                throw new FileNotFoundException("The playlist XML file was not found.", fullXmlPath);
            }

            XDocument document;

            try
            {
                document = XDocument.Load(fullXmlPath, LoadOptions.SetLineInfo);
            }
            catch (XmlException ex)
            {
                throw new InvalidDataException("The playlist file is not valid XML: " + fullXmlPath, ex);
            }

            XElement root = document.Root;

            if (root == null)
            {
                throw new InvalidDataException("The playlist XML file does not contain a root element.");
            }

            if (root.Name.LocalName != "directories")
            {
                throw CreateXmlError(root, "The root element must be <directories>.");
            }

            List<string> directories = new List<string>();

            IEnumerable<XElement> dirs = root.Elements("directory");

            if (dirs == null || dirs.Count() == 0)
            {
                throw new InvalidDataException("There are no directories listed to create playlists under.");
            }

            return dirs;
        }

        private static List<Autoplaylist> ParseAutoplaylists(XElement root, string relativePath)
        {
            XElement section = GetSingleOptionalElement(root, "autoPlaylists");

            if (section == null)
            {
                return new List<Autoplaylist>();
            }

            List<Autoplaylist> result = new List<Autoplaylist>();
            HashSet<string> playlistNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (XElement element in section.Elements("autoPlaylist"))
            {
                string name = GetRequiredElementValue(element, "name");
                string filterExpression = GetRequiredElementValue(element, "filterExpression");

                if (!playlistNames.Add(name))
                {
                    throw CreateXmlError(element, "Duplicate autoplaylist name: \"" + name + "\".");
                }

                result.Add(new Autoplaylist(name, filterExpression, relativePath));
            }

            ValidateUnexpectedChildren(section, "autoPlaylist");

            return result;
        }

        private static List<Manualplaylist> ParseManualplaylists(XElement root, string musicRootPath, string relativePath)
        {
            XElement section = GetSingleOptionalElement(root, "manualPlaylists");

            if (section == null)
            {
                return new List<Manualplaylist>();
            }

            List<Manualplaylist> result = new List<Manualplaylist>();
            HashSet<string> playlistNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (XElement element in section.Elements("manualPlaylist"))
            {
                string name = GetRequiredElementValue(element, "name");

                if (!playlistNames.Add(name))
                {
                    throw CreateXmlError(element, "Duplicate manual playlist name: \"" + name + "\".");
                }

                XElement tracklistElement = GetSingleRequiredElement(element, "tracklist");

                List<string> tracklist = new List<string>();

                foreach (XElement trackElement in tracklistElement.Elements("track"))
                {
                    string trackPath = Path.Combine(musicRootPath, trackElement.Value.Trim());

                    if (trackPath.Length == 0)
                    {
                        throw CreateXmlError(trackElement, "A <track> element cannot be empty.");
                    }

                    //if (!Path.Exists(trackPath))
                    //{
                    //    throw CreateXmlError(trackElement, "Track path not found: \"" + trackPath + "\".");
                    //}

                    tracklist.Add(trackPath);
                }

                ValidateUnexpectedChildren(tracklistElement, "track");

                result.Add(new Manualplaylist(name, tracklist, relativePath));
            }

            ValidateUnexpectedChildren(section, "manualPlaylist");

            return result;
        }

        private static string GetRequiredElementValue(XElement parent, string elementName)
        {
            XElement element = GetSingleRequiredElement(parent, elementName);

            string value = element.Value.Trim();

            if (value.Length == 0)
            {
                throw CreateXmlError(element, "<" + elementName + "> cannot be empty.");
            }

            return value;
        }

        private static XElement GetSingleRequiredElement(XElement parent, string elementName)
        {
            List<XElement> elements = parent.Elements(elementName).ToList();

            if (elements.Count == 0)
            {
                throw CreateXmlError(parent, "Required element <" + elementName + "> is missing.");
            }

            if (elements.Count > 1)
            {
                throw CreateXmlError(parent, "Only one <" + elementName + "> element is allowed.");
            }

            return elements[0];
        }

        private static XElement GetSingleOptionalElement(XElement parent, string elementName)
        {
            List<XElement> elements = parent.Elements(elementName).ToList();

            if (elements.Count > 1)
            {
                throw CreateXmlError(parent, "Only one <" + elementName + "> section is allowed.");
            }

            return elements.Count == 0 ? null : elements[0];
        }

        private static void ValidateUnexpectedChildren(XElement parent, params string[] permittedNames)
        {
            HashSet<string> permitted = new HashSet<string>(permittedNames, StringComparer.Ordinal);

            XElement unexpected = parent.Elements().FirstOrDefault(element => !permitted.Contains(element.Name.LocalName));

            if (unexpected != null)
            {
                throw CreateXmlError(unexpected, "Unexpected element <" + unexpected.Name.LocalName + ">.");
            }
        }

        private static InvalidDataException CreateXmlError(XElement element, string message)
        {
            IXmlLineInfo lineInfo = element;

            if (lineInfo.HasLineInfo())
            {
                message += " XML line " + lineInfo.LineNumber + ", position " + lineInfo.LinePosition + ".";
            }

            return new InvalidDataException(message);
        }

        #endregion

    }
}
