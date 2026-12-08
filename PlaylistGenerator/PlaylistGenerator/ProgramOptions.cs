namespace PlaylistGenerator
{
    public class ProgramOptions
    {
        public string PlaylistXmlPath { get; set; }
        public string LocalMusicRootPath { get; set; }
        public string ServerUri { get; set; }
        public string PlaylistSavePath { get; set; }
        public bool UseUnixFormat { get; set; }
        public bool UseSavedValues { get; set; }
        public bool ShowHelp { get; set; }

        public ProgramOptions()
        {

        }
    }
}
