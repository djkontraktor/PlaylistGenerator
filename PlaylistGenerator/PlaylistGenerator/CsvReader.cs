using System.Text;

namespace PlaylistGenerator
{
    public static class CsvReader
    {

        #region Public Members

        public static async Task<List<Autoplaylist>> ReadAutoplaylistCsv(string csvPath)
        {
            string csvContents = File.ReadAllText(csvPath, Encoding.UTF8);
            List<List<string>> rawAutoplaylists = await ParseAutoplaylistCsv(csvContents);
            List<Autoplaylist> autoplaylists = new List<Autoplaylist>();
            int lineNumber = 0;

            foreach (List<string> rawAutoplaylist in rawAutoplaylists)
            {
                lineNumber++;

                if (rawAutoplaylist.Count == 1 && string.IsNullOrWhiteSpace(rawAutoplaylist[0]))
                {
                    continue;
                }

                if (rawAutoplaylist.Count != 2)
                {
                    throw new FormatException("Autoplaylist CSV file line number " + lineNumber + " must contain exactly two columns.");
                }

                string playlistName = rawAutoplaylist[0].Trim();
                string filterExpression = rawAutoplaylist[1].Trim();

                if (playlistName.Length == 0 || filterExpression.Length == 0)
                {
                    throw new FormatException("Autoplaylist CSV file line number " + lineNumber + " contains an empty playlist name or filter expression.");
                }

                autoplaylists.Add(new Autoplaylist(playlistName, filterExpression));
            }

            return autoplaylists;
        }

        #endregion

        #region Private Members

        private static async Task<List<List<string>>> ParseAutoplaylistCsv(string csvContents)
        {
            List<List<string>> rawAutoplaylists = new List<List<string>>();
            List<string> rawAutoplaylist = new List<string>();
            StringBuilder field = new StringBuilder();
            bool quoted = false;

            for (int i = 0; i < csvContents.Length; i++)
            {
                char c = csvContents[i];

                if (quoted)
                {
                    if (c == '"' && i + 1 < csvContents.Length && csvContents[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else if (c == '"')
                    {
                        quoted = false;
                    }
                    else
                    {
                        field.Append(c);
                    }
                }
                else
                {
                    if (c == '"' && field.Length == 0)
                    {
                        quoted = true;
                    }
                    else if (c == ',')
                    {
                        rawAutoplaylist.Add(field.ToString());
                        field.Length = 0;
                    }
                    else if (c == '\r' || c == '\n')
                    {
                        if (c == '\r' && i + 1 < csvContents.Length && csvContents[i + 1] == '\n')
                        {
                            i++;
                        }

                        rawAutoplaylist.Add(field.ToString()); field.Length = 0;
                        rawAutoplaylists.Add(rawAutoplaylist);
                        rawAutoplaylist = new List<string>();
                    }
                    else
                    {
                        field.Append(c);
                    }
                }
            }

            if (quoted)
            {
                throw new FormatException("Autoplaylist CSV file ended inside a quoted field.");
            }

            if (field.Length > 0 || rawAutoplaylist.Count > 0)
            {
                rawAutoplaylist.Add(field.ToString());
                rawAutoplaylists.Add(rawAutoplaylist);
            }

            return rawAutoplaylists;
        }

        #endregion

    }
}
