using System.Xml;

namespace PlaylistGenerator
{
    public static class LibraryCacher
    {

        public static List<Track> CachedLibrary
        {
            get
            {
                return mLibrary;
            }
            set
            {
                mLibrary = value;
            }
        }

        private static string mCacheFileName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LibraryCache.xml");
        private static List<Track> mLibrary = new List<Track>();

        #region Public Members

        public static Track? FindTrack(string path)
        {
            return mLibrary.FirstOrDefault(t => string.Equals(t.Path, path, StringComparison.OrdinalIgnoreCase));
        }

        public static DateTime LoadLastSave()
        {
            if (System.IO.File.Exists(mCacheFileName))
            {
                try
                {
                    return LoadFromFile();
                }
                catch (Exception ex)
                {
                    System.IO.File.Delete(mCacheFileName);
                }
            }

            return DateTime.MinValue;
        }

        public static void UpdateSavedCache()
        {
            XmlWriterSettings settings = new XmlWriterSettings()
            {
                Async = true,
                Indent = true,
            };

            using (XmlWriter writer = XmlWriter.Create(mCacheFileName, settings))
            {
                writer.WriteStartDocument();
                writer.WriteStartElement("Items");
                
                foreach (Track track in mLibrary)
                {
                    track.Serialize(writer);
                }

                writer.WriteEndElement();
                writer.WriteEndDocument();
                writer.Flush();
            }
        }

        #endregion

        #region Private Members

        private static DateTime LoadFromFile()
        {
            mLibrary.Clear();

            XmlReaderSettings settings = new XmlReaderSettings()
            {
                Async = true,
                IgnoreWhitespace = true,
                IgnoreComments = true,
            };

            DateTime lastModified = File.GetLastWriteTime(mCacheFileName);

            using (System.Xml.XmlReader reader = System.Xml.XmlReader.Create(mCacheFileName, settings))
            {
                reader.MoveToContent();

                if (reader.LocalName != "Items")
                {
                    throw new XmlException("Expected <Items> root element in library cache XML.");
                }

                bool rootReadSuccess = reader.Read();

                if (!rootReadSuccess)
                {
                    throw new XmlException("Parsing library cache XML root failed.");
                }

                while (!reader.EOF)
                {
                    if (reader.NodeType == XmlNodeType.EndElement && reader.LocalName == "Items")
                    {
                        break;
                    }

                    if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "Track")
                    {
                        Track track = Track.Deserialize(reader);
                        mLibrary.Add(track);
                        continue;
                    }
                    else
                    {
                        bool lineReadSuccess = reader.Read();

                        if (!lineReadSuccess)
                        {
                            throw new XmlException("Parsing library cache XML track failed.");
                        }
                    }
                }
            }

            return lastModified;
        }

        #endregion

    }
}
