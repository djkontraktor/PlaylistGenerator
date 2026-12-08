namespace PlaylistGenerator
{
    public class Autoplaylist
    {
        public string Name { get; private set; }
        public string FilterExpression { get; private set; }

        public Autoplaylist(string playlistName, string filterExpression)
        {
            Name = playlistName;
            FilterExpression = filterExpression;
        }
    }
}
