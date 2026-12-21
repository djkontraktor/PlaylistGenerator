using System.Xml;

namespace PlaylistGenerator
{
    public static class AppData
    {

        #region Private Properties

        private static string mConfigPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Config.xml");

        #endregion

        #region Public Members

        public static ProgramOptions Load(out bool allFieldsLoaded)
        {
            ProgramOptions options = new ProgramOptions();
            string useUnixPathFormatStr;

            Dictionary<string, string> appData = LoadConfig();

            appData.TryGetValue(Globals.XmlPathName, out string xmlPath);
            appData.TryGetValue(Globals.MusicRootPathName, out string musicRootPath);
            appData.TryGetValue(Globals.ServerUriName, out string serverUri);
            appData.TryGetValue(Globals.PlaylistOutputPathName, out string playlistOutPath);

            if (!appData.TryGetValue(Globals.UseUnixFormatName, out useUnixPathFormatStr))
            {
                useUnixPathFormatStr = "true";
            }

            options.PlaylistXmlPath = xmlPath;
            options.LocalMusicRootPath = musicRootPath;
            options.ServerUri = serverUri;
            options.PlaylistSavePath = playlistOutPath;
            options.UseUnixFormat = useUnixPathFormatStr.ToLower().Contains("true");
            options.UseSavedValues = true;

            allFieldsLoaded = !string.IsNullOrWhiteSpace(xmlPath) &&
                !string.IsNullOrWhiteSpace(musicRootPath) &&
                !string.IsNullOrWhiteSpace(serverUri) &&
                !string.IsNullOrWhiteSpace(playlistOutPath) &&
                !string.IsNullOrWhiteSpace(useUnixPathFormatStr);

            return options;
        }

        public static void Save(ProgramOptions options)
        {
            Dictionary<string, string> appData = new Dictionary<string, string>();

            appData.Add(Globals.XmlPathName, options.PlaylistXmlPath);
            appData.Add(Globals.MusicRootPathName, options.LocalMusicRootPath);
            appData.Add(Globals.ServerUriName, options.ServerUri);
            appData.Add(Globals.PlaylistOutputPathName, options.PlaylistSavePath);
            appData.Add(Globals.UseUnixFormatName, options.UseUnixFormat.ToString());

            SaveConfig(appData);
        }

        #endregion

        #region Private Members

        private static void SaveConfig(Dictionary<string, string> config)
        {
            ArgumentNullException.ThrowIfNull(config);

            ValidateConfigPath();

            string fullPath = Path.GetFullPath(mConfigPath);
            string directory = Path.GetDirectoryName(fullPath);

            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string temporaryPath = fullPath + ".tmp";

            XmlWriterSettings settings = new XmlWriterSettings
            {
                Indent = true,
                IndentChars = "    ",
                NewLineChars = Environment.NewLine,
                NewLineHandling = NewLineHandling.Replace,
                Encoding = new System.Text.UTF8Encoding(false)
            };

            try
            {
                using (XmlWriter writer = XmlWriter.Create(temporaryPath, settings))
                {
                    writer.WriteStartDocument();
                    writer.WriteStartElement("Configuration");

                    foreach (KeyValuePair<string, string> item in config)
                    {
                        writer.WriteStartElement("Entry");
                        writer.WriteAttributeString("Key", item.Key);

                        // WriteString safely escapes XML-sensitive characters.
                        writer.WriteString(item.Value ?? string.Empty);

                        writer.WriteEndElement();
                    }

                    writer.WriteEndElement();
                    writer.WriteEndDocument();
                }

                ReplaceFile(temporaryPath, fullPath);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }

        private static Dictionary<string, string> LoadConfig()
        {
            ValidateConfigPath();

            string fullPath = Path.GetFullPath(mConfigPath);
            Dictionary<string, string> config = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            if (!File.Exists(fullPath))
            {
                return config;
            }

            XmlReaderSettings settings = new XmlReaderSettings
            {
                IgnoreComments = true,
                IgnoreWhitespace = true,
                DtdProcessing = DtdProcessing.Prohibit
            };

            using (System.Xml.XmlReader reader = System.Xml.XmlReader.Create(fullPath, settings))
            {
                reader.MoveToContent();

                if (reader.NodeType != XmlNodeType.Element || reader.Name != "Configuration")
                {
                    throw new InvalidDataException("The configuration file does not contain a valid Configuration root element.");
                }

                if (reader.IsEmptyElement)
                {
                    return config;
                }

                reader.ReadStartElement("Configuration");

                while (reader.MoveToContent() == XmlNodeType.Element)
                {
                    if (reader.Name != "Entry")
                    {
                        // Ignore unrecognized elements for forward compatibility.
                        reader.Skip();
                        continue;
                    }

                    string key = reader.GetAttribute("Key");

                    if (string.IsNullOrEmpty(key))
                    {
                        throw new InvalidDataException("A configuration entry contains no Key attribute.");
                    }

                    string value = reader.ReadElementContentAsString();

                    // A later duplicate entry replaces the earlier value.
                    config[key] = value;
                }

                reader.ReadEndElement();
            }

            return config;
        }

        private static void ValidateConfigPath()
        {
            if (string.IsNullOrWhiteSpace(mConfigPath))
            {
                throw new InvalidOperationException("App config .xml path has not been specified.");
            }
        }

        private static void ReplaceFile(string temporaryPath, string finalPath)
        {
            if (File.Exists(finalPath))
            {
                string backupPath = finalPath + ".bak";

                try
                {
                    File.Replace(temporaryPath, finalPath, backupPath, true);

                    if (File.Exists(backupPath))
                    {
                        File.Delete(backupPath);
                    }

                    return;
                }
                catch (PlatformNotSupportedException)
                {
                    // Fall back to delete and move.
                }
                catch (IOException)
                {
                    // Fall back when File.Replace is unavailable for this volume.
                }

                File.Delete(finalPath);
            }

            File.Move(temporaryPath, finalPath);
        }

        #endregion

    }
}
