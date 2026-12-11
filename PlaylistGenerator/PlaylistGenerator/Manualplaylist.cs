namespace PlaylistGenerator
{
    public class Manualplaylist
    {
        public string Name { get; private set; }
        public List<string> Tracklist { get; private set; }
        public string RelativePath { get; private set; }

        public Manualplaylist(string name, List<string> tracklist, string relativePath)
        {
            Name = name;
            Tracklist = tracklist;
            RelativePath = relativePath;
        }
    }
}
