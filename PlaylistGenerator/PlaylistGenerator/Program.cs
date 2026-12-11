namespace PlaylistGenerator
{
    internal static class Program
    {
        private static async Task<int> Main(string[] args)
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

            return await ProgramRun(options);
        }

        #region Private Members

        private static async Task<int> ProgramRun(ProgramOptions options)
        {
            Progress<ProgressReport> progress = new Progress<ProgressReport>(report =>
            {
                Console.WriteLine($"{report.Status}, {report.PercentComplete}% complete");
            });

            await Task.Run(() => RunTheOutput(options, progress));

            if (!options.UseSavedValues)
            {
                SaveAppConfig(options);
            }
            
            return 0;
        }

        private static async Task RunTheOutput(ProgramOptions options, IProgress<ProgressReport> progress)
        {
            Node expression;
            List<Track> playlist;
            string outputPath;

            PlaylistCollection allPlaylists = await XmlReader.Parse(options.PlaylistXmlPath, options.LocalMusicRootPath, options.PlaylistSavePath);

            List<Autoplaylist> autoplaylists = new List<Autoplaylist>(allPlaylists.Autoplaylists);
            List<Manualplaylist> manualplaylists = new List<Manualplaylist>(allPlaylists.Manualplaylists);

            progress.Report(new ProgressReport
            {
                PercentComplete = 0,
                Status = "Loaded playlist .xml.",
            });

            List<Track> tracks = await LoadTracks(options.LocalMusicRootPath);

            progress.Report(new ProgressReport
            {
                Status = "Loaded source tracks.",
            });

            int failedPlaylists = 0;

            int totalPoints = autoplaylists.Count + manualplaylists.Count;
            int thisPoint = 1;

            foreach (Autoplaylist autoPlaylist in autoplaylists)
            {
                try
                {
                    expression = new QueryParser(autoPlaylist.FilterExpression).Parse();

                    playlist = tracks
                        .Where(t => expression.Evaluate(t))
                        .OrderBy(t => t.Artist, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(t => t.Album, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(t => t.DiscNumber)
                        .ThenBy(t => t.TrackNumber)
                        .ThenBy(t => t.Title, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(t => t.LocalPath, StringComparer.OrdinalIgnoreCase)
                        .ToList();

                    string playlistSavePath = Path.Combine(options.PlaylistSavePath, autoPlaylist.RelativePath);

                    outputPath = await PlaylistWriter.WriteM3U8AutoPlaylistFile(playlist, autoPlaylist.Name, playlistSavePath, options.LocalMusicRootPath, options.ServerUri, options.UseUnixFormat);

                    progress.Report(new ProgressReport
                    {
                        Status = $"{autoPlaylist.Name}: {playlist.Count} tracks -> {outputPath}",
                    });
                }
                catch (Exception ex)
                {
                    failedPlaylists++;
                    progress.Report(new ProgressReport
                    {
                        Status = "Operation FAILED: " + ex.Message,
                    });
                }

                progress.Report(new ProgressReport
                {
                    PercentComplete = (int)(((double)thisPoint / (double)totalPoints) * 100d),
                });

                thisPoint++;
            }

            foreach (Manualplaylist manualPlaylist in manualplaylists)
            {
                try
                {
                    string playlistSavePath = Path.Combine(options.PlaylistSavePath, manualPlaylist.RelativePath);

                    outputPath = await PlaylistWriter.WriteM3U8ManualPlaylistFile(manualPlaylist, playlistSavePath, options.LocalMusicRootPath, options.ServerUri, options.UseUnixFormat);

                    progress.Report(new ProgressReport
                    {
                        Status = $"{manualPlaylist.Name}: {manualPlaylist.Tracklist.Count} tracks -> {outputPath}",
                    });
                }
                catch (Exception ex)
                {
                    failedPlaylists++;
                    progress.Report(new ProgressReport
                    {
                        Status = "Operation FAILED: " + ex.Message,
                    });
                }

                progress.Report(new ProgressReport
                {
                    PercentComplete = (int)(((double)thisPoint / (double)totalPoints) * 100d),
                });

                thisPoint++;
            }

            progress.Report(new ProgressReport
            {
                PercentComplete = 100,
                Status = $"Complete, {failedPlaylists} failed.",
            });
        }

        private static async Task<List<Track>> LoadTracks(string root)
        {
            List<Track> tracks = new List<Track>();
            int skipped = 0;
            IEnumerable<string> paths = EnumerateFilesSafe(root);

            foreach (string path in paths)
            {
                if (!Globals.AudioExtensions.Contains(Path.GetExtension(path)))
                {
                    continue;
                }

                try
                {
                    using (TagLib.File mediaFile = TagLib.File.Create(path))
                    {
                        tracks.Add(Track.FromFile(path, mediaFile));
                    }
                }
                catch (Exception ex)
                {
                    skipped++;
                    Console.Error.WriteLine("Skipping '{0}': {1}", path, ex.Message);
                }
            }

            if (skipped != 0)
            {
                Console.Error.WriteLine("Skipped {0} unreadable or unsupported files.", skipped);
            }

            return tracks;
        }

        private static ProgramOptions CheckSavedValues(ProgramOptions options, out int exitCode)
        {
            ProgramOptions loadedOptions = LoadAppConfig(out bool loadSuccess);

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

        private static ProgramOptions LoadAppConfig(out bool allFieldsLoaded)
        {
            ProgramOptions options = new ProgramOptions();
            string useUnixPathFormatStr;

            Dictionary<string, string> appData = AppData.LoadConfig();

            appData.TryGetValue(Globals.XmlPathName, out string xmlPath);
            appData.TryGetValue(Globals.MusicRootPathName, out string musicRootPath);
            appData.TryGetValue(Globals.ServerUriName, out string serverUri);
            appData.TryGetValue(Globals.PlaylistOutputPathName, out string playlistOutPath);

            if (!appData.TryGetValue(Globals.UseUnixFormatName, out useUnixPathFormatStr))
            {
                useUnixPathFormatStr = "true";
            }

            options.PlaylistXmlPath = xmlPath;
            options.LocalMusicRootPath = musicRootPath;
            options.ServerUri = serverUri;
            options.PlaylistSavePath = playlistOutPath;
            options.UseUnixFormat = useUnixPathFormatStr.ToLower().Contains("true");
            options.UseSavedValues = true;

            allFieldsLoaded = !string.IsNullOrWhiteSpace(xmlPath) &&
                !string.IsNullOrWhiteSpace(musicRootPath) &&
                !string.IsNullOrWhiteSpace(serverUri) &&
                !string.IsNullOrWhiteSpace(playlistOutPath) &&
                !string.IsNullOrWhiteSpace(useUnixPathFormatStr);

            return options;
        }

        private static void SaveAppConfig(ProgramOptions options)
        {
            Dictionary<string, string> appData = new Dictionary<string, string>();

            appData.Add(Globals.XmlPathName, options.PlaylistXmlPath);
            appData.Add(Globals.MusicRootPathName, options.LocalMusicRootPath);
            appData.Add(Globals.ServerUriName, options.ServerUri);
            appData.Add(Globals.PlaylistOutputPathName, options.PlaylistSavePath);
            appData.Add(Globals.UseUnixFormatName, options.UseUnixFormat.ToString());

            AppData.SaveConfig(appData);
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

        private static IEnumerable<string> EnumerateFilesSafe(string root)
        {
            Stack<string> pending = new Stack<string>();
            pending.Push(root);

            while (pending.Count > 0)
            {
                string directory = pending.Pop();
                string[] files;
                string[] subdirectories;

                try
                {
                    files = Directory.GetFiles(directory);
                    subdirectories = Directory.GetDirectories(directory);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("Cannot scan '{0}': {1}", directory, ex.Message);
                    continue;
                }

                foreach (string file in files)
                {
                    yield return file;
                }

                foreach (string subdirectory in subdirectories)
                {
                    pending.Push(subdirectory);
                }
            }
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