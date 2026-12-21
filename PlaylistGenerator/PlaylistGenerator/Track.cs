using System.Globalization;
using System.Xml;
using TagLib;

namespace PlaylistGenerator
{
    public class Track
    {

        #region Public Properties

        public string Path { get; private set; }

        public string Title
        {
            get
            {
                return First(TagType.Title);
            }
            set
            {
                Add(TagType.Title, value);
            }
        }

        public string Album
        {
            get
            {
                return First(TagType.Album);
            }
            set
            {
                Add(TagType.Album, value);
            }
        }

        public string Artist
        {
            get
            {
                return First(TagType.Artist);
            }
            set
            {
                Add(TagType.Artist, value);
            }
        }

        public string AlbumArtist
        {
            get
            {
                return First(TagType.AlbumArtist);
            }
            set
            {
                Add(TagType.AlbumArtist, value);
            }
        }

        public string Genre
        {
            get
            {
                return First(TagType.Genre);
            }
            set
            {
                Add(TagType.Genre, value);
            }
        }

        public string Comment
        {
            get
            {
                return First(TagType.Comment);
            }
            set
            {
                Add(TagType.Comment, value);
            }
        }

        public string Grouping
        {
            get
            {
                return First(TagType.Grouping);
            }
            set
            {
                Add(TagType.Grouping, value);
            }
        }

        public uint Date
        {
            get
            {
                uint.TryParse(First(TagType.Date), out uint result);
                return result;
            }
            set
            {
                Add(TagType.Date, value.ToString());
            }
        }

        public uint Year
        {
            get
            {
                uint.TryParse(First(TagType.Year), out uint result);
                return result;
            }
            set
            {
                Add(TagType.Year, value.ToString());
            }
        }

        public uint StarRating
        {
            get
            {
                uint.TryParse(First(TagType.StarRating), out uint result);
                return result;
            }
            set
            {
                Add(TagType.StarRating, value.ToString());
            }
        }

        public uint Tempo
        {
            get
            {
                uint.TryParse(First(TagType.Tempo), out uint result);
                return result;
            }
            set
            {
                Add(TagType.Tempo, value.ToString());
            }
        }

        public uint TrackNumber
        {
            get
            {
                uint.TryParse(First(TagType.TrackNumber), out uint result);
                return result;
            }
            set
            {
                Add(TagType.TrackNumber, value.ToString());
            }
        }

        public uint DiscNumber
        {
            get
            {
                uint.TryParse(First(TagType.DiscNumber), out uint result);
                return result;
            }
            set
            {
                Add(TagType.DiscNumber, value.ToString());
            }
        }

        public string Producer
        {
            get
            {
                return First(TagType.Producer);
            }
            set
            {
                Add(TagType.Producer, value);
            }
        }

        #endregion

        #region Private Properties

        private readonly Dictionary<TagType, List<string>> mFields = new Dictionary<TagType, List<string>>();

        #endregion

        #region Public Members

        public static Track FromFile(string path, TagLib.File file)
        {
            Tag tag = file.Tag;

            Track result = new Track
            {
                Path = path,
                TrackNumber = tag.Track,
                DiscNumber = tag.Disc
            };

            result.Add(TagType.Title, tag.Title);
            result.Add(TagType.Album, tag.Album);
            result.Add(TagType.Artist, tag.Performers);
            result.Add(TagType.AlbumArtist, tag.AlbumArtists);
            result.Add(TagType.Genre, tag.Genres);
            result.Add(TagType.Comment, tag.Comment);
            result.Add(TagType.Grouping, tag.Grouping);
            result.Add(TagType.Date, tag.Year == 0 ? null : tag.Year.ToString(CultureInfo.InvariantCulture));
            result.Add(TagType.Year, tag.Year == 0 ? null : tag.Year.ToString(CultureInfo.InvariantCulture));
            string rating = TagReaderExtended.GetCustomTag<string>(file, CustomTagName.STARRATING);
            result.Add(TagType.StarRating, rating);
            result.Add(TagType.Tempo, tag.BeatsPerMinute == 0 ? null : tag.BeatsPerMinute.ToString(CultureInfo.InvariantCulture));
            result.Add(TagType.TrackNumber, tag.Track == 0 ? null : tag.Track.ToString(CultureInfo.InvariantCulture));
            result.Add(TagType.DiscNumber, tag.Disc == 0 ? null : tag.Disc.ToString(CultureInfo.InvariantCulture));
            string producers = TagReaderExtended.GetCustomTag<string>(file, CustomTagName.PRODUCER);

            if (!string.IsNullOrWhiteSpace(producers))
            {
                result.Add(TagType.Producer, producers.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(p => p.Trim()));
            }

            ReadId3v2CustomFields(file, result);
            return result;
        }

        public void Serialize(XmlWriter writer)
        {
            writer.WriteStartElement(null, "Track", null);
            writer.WriteElementString(null, "Path", null, this.Path);
            writer.WriteElementString(null, "Title", null, this.Title);
            writer.WriteElementString(null, "Album", null, this.Album);
            writer.WriteElementString(null, "Artist", null, this.Artist);
            writer.WriteElementString(null, "AlbumArtist", null, this.AlbumArtist);
            writer.WriteElementString(null, "Genre", null, this.Genre);
            writer.WriteElementString(null, "Comment", null, this.Comment);
            writer.WriteElementString(null, "Grouping", null, this.Grouping);
            writer.WriteElementString(null, "Date", null, this.Date.ToString());
            writer.WriteElementString(null, "Year", null, this.Year.ToString());
            writer.WriteElementString(null, "StarRating", null, this.StarRating.ToString());
            writer.WriteElementString(null, "Tempo", null, this.Tempo.ToString());
            writer.WriteElementString(null, "TrackNumber", null, this.TrackNumber.ToString());
            writer.WriteElementString(null, "DiscNumber", null, this.DiscNumber.ToString());
            writer.WriteElementString(null, "Producer", null, this.Producer);
            writer.WriteEndElement();
        }

        public static Track Deserialize(System.Xml.XmlReader reader)
        {
            Track track = new Track();

            reader.ReadStartElement("Track");

            while (reader.NodeType != XmlNodeType.EndElement)
            {
                if (reader.NodeType != XmlNodeType.Element)
                {
                    if (!reader.Read())
                    {
                        throw new XmlException("Unexpected end of library cache XML.");
                    }

                    continue;
                }

                switch (reader.LocalName)
                {
                    case "Path":
                        track.Path = reader.ReadElementContentAsString();
                        break;
                    case "Title":
                        track.Title = reader.ReadElementContentAsString();
                        break;
                    case "Album":
                        track.Album = reader.ReadElementContentAsString();
                        break;
                    case "Artist":
                        track.Artist = reader.ReadElementContentAsString();
                        break;
                    case "AlbumArtist":
                        track.AlbumArtist = reader.ReadElementContentAsString();
                        break;
                    case "Genre":
                        track.Genre = reader.ReadElementContentAsString();
                        break;
                    case "Comment":
                        track.Comment = reader.ReadElementContentAsString();
                        break;
                    case "Grouping":
                        track.Grouping = reader.ReadElementContentAsString();
                        break;
                    case "Date":
                        track.Date = XmlConvert.ToUInt32(reader.ReadElementContentAsString());
                        break;
                    case "Year":
                        track.Year = XmlConvert.ToUInt32(reader.ReadElementContentAsString());
                        break;
                    case "StarRating":
                        track.StarRating = XmlConvert.ToUInt32(reader.ReadElementContentAsString());
                        break;
                    case "Tempo":
                        track.Tempo = XmlConvert.ToUInt32(reader.ReadElementContentAsString());
                        break;
                    case "TrackNumber":
                        track.TrackNumber = XmlConvert.ToUInt32(reader.ReadElementContentAsString());
                        break;
                    case "DiscNumber":
                        track.DiscNumber = XmlConvert.ToUInt32(reader.ReadElementContentAsString());
                        break;
                    case "Producer":
                        track.Producer = reader.ReadElementContentAsString();
                        break;
                    default:
                        reader.Skip();
                        break;
                }
            }

            reader.ReadEndElement();

            return track;
        }

        #endregion

        #region Private Members

        private void Add(TagType tag, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            Add(tag, new[] { value });
        }

        private void Add(TagType tag, IEnumerable<string> values)
        {
            if (values == null)
            {
                return;
            }

            List<string> list;

            if (!mFields.TryGetValue(tag, out list))
            {
                list = new List<string>();
                mFields.Add(tag, list);
            }

            foreach (string value in values)
            {
                if (!string.IsNullOrWhiteSpace(value) && !list.Contains(value, StringComparer.OrdinalIgnoreCase))
                {
                    list.Add(value.Trim());
                }
            }
        }

        private string First(TagType tag)
        {
            IList<string> values = Get(tag);
            return values.Count == 0 ? string.Empty : values[0];
        }

        public IList<string> Get(TagType tag)
        {
            List<string> values;
            return mFields.TryGetValue(tag, out values) ? values : (IList<string>)new string[0];
        }

        private static void ReadId3v2CustomFields(TagLib.File file, Track result)
        {
            TagLib.Id3v2.Tag id3 = file.GetTag(TagTypes.Id3v2, false) as TagLib.Id3v2.Tag;

            if (id3 == null)
            {
                return;
            }

            foreach (TagLib.Id3v2.UserTextInformationFrame frame in id3.GetFrames<TagLib.Id3v2.UserTextInformationFrame>())
            {
                string key = frame.Description == null ? string.Empty : frame.Description.Trim();

                if (key.Length == 0)
                {
                    continue;
                }

                TagType tag = TagDefs.All.FirstOrDefault(t => t.Value == key).Key;

                // PRODUCER is handled separately.
                if (tag.Equals(TagType.Producer))
                {
                    continue;
                }

                result.Add(tag, frame.Text);
            }
        }

        #endregion

    }
}
