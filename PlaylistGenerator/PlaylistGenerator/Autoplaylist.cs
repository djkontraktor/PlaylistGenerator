namespace PlaylistGenerator
{
    public class Autoplaylist
    {
        public string Name { get; set; }
        public string FilterExpression { get; set; }
        public string RelativePath { get; private set; }

        public Autoplaylist(string playlistName, string filterExpression, string relativePath)
        {
            Name = playlistName;
            FilterExpression = filterExpression;
            RelativePath = relativePath;
        }
    }
}
