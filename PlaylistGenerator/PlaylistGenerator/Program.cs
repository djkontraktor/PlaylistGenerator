namespace PlaylistGenerator
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            ProgramOptions options = ParseArguments(args);

            if (options.ShowHelp)
            {
                PrintHelp();
                return 0;
            }

            options = CheckSavedValues(options, out int exitCode);

            if (exitCode != 0)
            {
                return exitCode;
            }

            return ProgramRun(options);
        }

        #region Private Members

        private static int ProgramRun(ProgramOptions options)
        {
            Node expression;
            List<Track> playlist;
            string outputPath;

            PlaylistCollection allPlaylists = PlaylistXmlReader.Parse(options.PlaylistXmlPath, options.PlaylistSavePath);

            LibraryScanner libScanner = new LibraryScanner(options.LocalMusicRootPath);

            List<Track> tracks = libScanner.Scan();

            PlaylistWriter.WritePlaylistCollection(options, allPlaylists, tracks);

            if (!options.UseSavedValues)
            {
                AppData.Save(options);
            }
            
            return 0;
        }

        private static ProgramOptions CheckSavedValues(ProgramOptions options, out int exitCode)
        {
            ProgramOptions loadedOptions = AppData.Load(out bool loadSuccess);

            if (!options.ShowHelp && options.UseSavedValues && !loadSuccess)
            {
                Console.WriteLine("There are no saved values yet. Please run the program once, then you can run with the -s argument.");
                PrintHelp();
                exitCode = 1;
                return null;
            }

            exitCode = 0;

            if (options.UseSavedValues)
            {
                return loadedOptions;
            }
            else
            {
                return options;
            }
        }

        private static ProgramOptions ParseArguments(string[] args)
        {
            ProgramOptions options = new ProgramOptions();

            for (int i = 0; i < args.Length; i++)
            {
                string argument = args[i];

                switch (argument.ToLowerInvariant())
                {
                    case "-h":
                    case "--help":
                    case "/?":
                        options.ShowHelp = true;
                        break;

                    case "-x":
                    case "--xmlPath":
                        options.PlaylistXmlPath = GetRequiredValue(args, ref i, argument);
                        break;

                    case "-m":
                    case "--musicRootPath":
                        options.LocalMusicRootPath = GetRequiredValue(args, ref i, argument);
                        break;

                    case "-w":
                    case "--serverUri":
                        options.ServerUri = GetRequiredValue(args, ref i, argument);
                        break;

                    case "-p":
                    case "--playlistOutputPath":
                        options.PlaylistSavePath = GetRequiredValue(args, ref i, argument);
                        break;

                    case "-u":
                    case "--unixFormattedPlaylists":
                        string boolText = GetRequiredValue(args, ref i, argument);
                        options.UseUnixFormat = boolText.ToLower().Contains("true");
                        break;

                    case "-s":
                    case "--useSaveValues":
                        options.UseSavedValues = true;
                        break;

                    default:
                        break;
                }
            }

            return options;
        }

        private static string GetRequiredValue(string[] args, ref int index, string optionName)
        {
            if (index + 1 >= args.Length)
            {
                throw new ArgumentException("Option '" + optionName + "' requires a value.");
            }

            string value = args[++index];

            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Option '" + optionName + "' requires a non-empty value.");
            }

            return value;
        }

        private static void PrintHelp()
        {
            Console.WriteLine("Usage:");
            Console.WriteLine("  PlaylistGenerator --xmlPath <path> --musicRootPath <path> --serverUri <path> --playlistOutputPath <path> --unixFormattedPlaylists <bool>");
            Console.WriteLine();
            Console.WriteLine("Options:");
            Console.WriteLine("  -x, --xmlPath <path>                     Path to the playlist definitions file .xml");
            Console.WriteLine("  -m, --musicRootPath <path>               Path to the directory container for all music files to share");
            Console.WriteLine("  -w, --serverUri <path>                   URI to the desired server share location, i.e. http://123.456.789.0:12345/Music");
            Console.WriteLine("  -p, --playlistOutputPath <path>          Path that all of the .m3u8 output playlists will be generated in");
            Console.WriteLine("  -u, --unixFormattedPlaylists <bool>      Use UNIX/Mac formatted paths in the generated .m3u8 playlists (use true for iOS client compatibility)");
            Console.WriteLine("  -h, --help                               Show help");
        }

        #endregion

    }
}