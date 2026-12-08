namespace PlaylistGenerator
{
    public static class Globals
    {
        public static readonly List<string> AudioExtensions = new List<string>()
        {
            ".mp3", ".m4a", ".m4b", ".aac", ".flac", ".ogg", ".oga",
            ".opus", ".wav", ".wma", ".aiff", ".aif", ".ape", ".wv", ".mpc"
        };

        public static readonly List<string> SupportedPlaylistExtensions = new List<string>()
        {
            ".m3u",
            ".m3u8",
        };

        public const string XmlPathName = "XmlPath";
        public const string MusicRootPathName = "LocalMusicPath";
        public const string ServerUriName = "ServerUri";
        public const string PlaylistOutputPathName = "PlaylistOutputPath";
        public const string UseUnixFormatName = "UseUnixFormattedPath";
    }
}
