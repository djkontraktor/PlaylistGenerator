namespace PlaylistGenerator
{
    public class ParsedTrackName
    {
        public string Artist { get; private set; }
        public string Title { get; private set; }
        public bool HasArtistAndTitle { get; private set; }

        public ParsedTrackName(string artist, string title, bool hasArtistAndTitle)
        {
            Artist = artist;
            Title = title;
            HasArtistAndTitle = hasArtistAndTitle;
        }
    }
}
