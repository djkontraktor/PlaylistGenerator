namespace PlaylistGenerator
{
    public class Autoplaylist
    {
        public string Name { get; private set; }
        public string FilterExpression { get; private set; }
        public string RelativePath { get; private set; }

        public Autoplaylist(string playlistName, string filterExpression, string relativePath)
        {
            Name = playlistName;
            FilterExpression = filterExpression;
            RelativePath = relativePath;
        }
    }
}
