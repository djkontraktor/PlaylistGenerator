namespace PlaylistGenerator
{
    public class LibraryScanner
    {
        private string mLibraryRootPath;

        public LibraryScanner(string libraryRootPath)
        {
            mLibraryRootPath = libraryRootPath;
        }

        public List<Track> Scan()
        {
            List<Track> tracks = new List<Track>();
            IEnumerable<string> paths = EnumerateFilesSafe(mLibraryRootPath);
            int skipped = 0;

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

            LibraryCacher.CachedLibrary = tracks;

            return tracks;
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

    }
}
