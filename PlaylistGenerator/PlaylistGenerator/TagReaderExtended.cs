using TagLib;
using TagLib.Id3v2;

namespace PlaylistGenerator
{
    public static class TagReaderExtended
    {

        public static T GetCustomTag<T>(TagLib.File file, CustomTagName tag, string appleNamespace = "com.apple.iTunes")
        {
            string tagName = tag.ToString();
            return GetCustomTag<T>(file, tagName, appleNamespace);
        }

        public static T GetCustomTag<T>(TagLib.File file, string tagName, string appleNamespace = "com.apple.iTunes")
        {
            if (string.IsNullOrWhiteSpace(tagName))
            {
                throw new ArgumentException("Tag name is required.", nameof(tagName));
            }

            // MP3: ID3v2 user-defined text (TXXX)
            TagLib.Id3v2.Tag id3 = file.GetTag(TagTypes.Id3v2) as TagLib.Id3v2.Tag;

            if (id3 != null)
            {
                string value = id3?.GetFrames<UserTextInformationFrame>().FirstOrDefault(f => string.Equals(f.Description, tagName, StringComparison.OrdinalIgnoreCase))?.Text?.FirstOrDefault();

                if (value != null)
                {
                    return (T)Convert.ChangeType(value, typeof(T));
                }
            }

            // FLAC / OGG: Xiph comments
            TagLib.Ogg.XiphComment xiph = file.GetTag(TagTypes.Xiph) as TagLib.Ogg.XiphComment;

            if (xiph != null)
            {
                string value = xiph.GetFirstField(tagName);

                if (value != null)
                {
                    return (T)Convert.ChangeType(value, typeof(T));
                }
            }

            // M4A / MP4: Apple freeform metadata
            TagLib.Mpeg4.AppleTag apple = file.GetTag(TagTypes.Apple) as TagLib.Mpeg4.AppleTag;

            if (apple != null)
            {
                string value = apple.GetDashBox(appleNamespace, tagName);

                if (value != null)
                {
                    return (T)Convert.ChangeType(value, typeof(T));
                }
            }

            // Custom tag not found
            return default(T);
        }

    }
}
