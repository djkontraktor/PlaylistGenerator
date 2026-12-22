namespace PlaylistGenerator
{
    public class Autoplaylist
    {
        public string Name { get; set; }
        public string FilterExpression { get; set; }
        public string RelativePath { get; set; }

        public Autoplaylist(string playlistName, string filterExpression, string relativePath)
        {
            Name = playlistName;
            FilterExpression = filterExpression;
            RelativePath = relativePath;
        }

        private Autoplaylist()
        {

        }

        public Autoplaylist DeepClone()
        {
            return new Autoplaylist
            {
                Name = Name,
                FilterExpression = FilterExpression,
                RelativePath = RelativePath,
            };
        }

    }
}
