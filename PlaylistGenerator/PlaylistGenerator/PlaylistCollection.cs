namespace PlaylistGenerator
{
    public class PlaylistCollection
    {
        public List<Autoplaylist> Autoplaylists { get; private set; }
        public List<Manualplaylist> Manualplaylists { get; private set; }

        public PlaylistCollection(List<Autoplaylist> autoplaylists, List<Manualplaylist> manualplaylists)
        {
            Autoplaylists = autoplaylists;
            Manualplaylists = manualplaylists;
        }
    }
}
