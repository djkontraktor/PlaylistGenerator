namespace PlaylistGenerator
{
    public static class TagDefs
    {
        public static Dictionary<TagType, string> All = new Dictionary<TagType, string>
        {
            { TagType.Title, "TITLE" },
            { TagType.Album, "ALBUM" },
            { TagType.Artist, "ARTIST" },
            { TagType.AlbumArtist, "ALBUM ARTIST" },
            { TagType.Genre, "GENRE" },
            { TagType.Comment, "COMMENT" },
            { TagType.Date, "DATE" },
            { TagType.Year, "YEAR" },
            { TagType.StarRating, "STARRATING" },
            { TagType.Tempo, "TEMPO" },
            { TagType.TrackNumber, "TRACKNUMBER" },
            { TagType.DiscNumber, "DISCNUMBER" },
            { TagType.Producer, "PRODUCER" },
        };
    }
}
