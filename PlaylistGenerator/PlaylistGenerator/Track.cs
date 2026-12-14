using System.Globalization;
using TagLib;

namespace PlaylistGenerator
{
    public class Track
    {

        #region Public Properties

        public string LocalPath { get; private set; }

        public string Artist
        {
            get
            {
                return First("ARTIST");
            }
        }

        public string Album
        {
            get
            {
                return First("ALBUM");
            }
        }

        public string Title
        {
            get
            {
                return First("TITLE");
            }
        }

        public uint TrackNumber { get; private set; }
        public uint DiscNumber { get; private set; }

        #endregion

        #region Private Properties

        private readonly Dictionary<string, List<string>> mFields = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        #endregion

        #region Public Members

        public IList<string> Get(string key)
        {
            List<string> values;
            return mFields.TryGetValue(key, out values) ? values : (IList<string>)new string[0];
        }

        public static async Task<Track> FromFile(string path, TagLib.File file)
        {
            Tag tag = file.Tag;

            Track result = new Track
            {
                LocalPath = path,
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
            string key = TagDefs.All[tag];

            if (!mFields.TryGetValue(key, out list))
            {
                list = new List<string>();
                mFields.Add(key, list);
            }

            foreach (string value in values)
            {
                if (!string.IsNullOrWhiteSpace(value) && !list.Contains(value, StringComparer.OrdinalIgnoreCase))
                {
                    list.Add(value.Trim());
                }
            }
        }

        private string First(string key)
        {
            IList<string> values = Get(key);
            return values.Count == 0 ? string.Empty : values[0];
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
