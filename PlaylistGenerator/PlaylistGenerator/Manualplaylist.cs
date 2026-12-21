namespace PlaylistGenerator
{
    public class Manualplaylist
    {
        public string Name { get; set; }
        public List<string> Tracklist { get; set; }
        public string RelativePath { get; set; }

        public Manualplaylist(string name, List<string> tracklist, string relativePath)
        {
            Name = name;
            Tracklist = tracklist;
            RelativePath = relativePath;
        }
    }
}
