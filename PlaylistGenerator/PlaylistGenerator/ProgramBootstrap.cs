namespace PlaylistGenerator
{
    public static class ProgramBootstrap
    {
        public static ProgramOptions Init()
        {
            return Program.LoadAppConfig(out bool allFieldsLoaded);
        }
    }
}
