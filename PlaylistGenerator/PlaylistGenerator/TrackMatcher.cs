using System.Globalization;
using System.Text;

namespace PlaylistGenerator
{
    public static class TrackMatcher
    {

        #region Public Members

        public static Track FindClosestMatch(string trackText, IEnumerable<Track> tracks)
        {
            double similarity;

            return FindClosestMatch(trackText, tracks, out similarity);
        }

        public static Track FindClosestMatch(string trackText, IEnumerable<Track> tracks, out double similarity)
        {
            similarity = 0.0;

            if (string.IsNullOrWhiteSpace(trackText) || tracks == null)
            {
                return null;
            }

            ParsedTrackName requestedTrack = ParseTrackName(trackText);

            Track bestTrack = null;
            double bestScore = -1.0;

            foreach (Track track in tracks)
            {
                if (track == null)
                {
                    continue;
                }

                double score = CalculateTrackSimilarity(requestedTrack, track);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestTrack = track;
                }
            }

            if (bestTrack != null)
            {
                similarity = bestScore;
            }

            return bestTrack;
        }

        public static Track FindClosestMatch(string trackText, IEnumerable<Track> tracks, double minimumSimilarity, out double similarity)
        {
            if (minimumSimilarity < 0.0 || minimumSimilarity > 1.0)
            {
                throw new ArgumentOutOfRangeException("minimumSimilarity", "The minimum similarity must be between 0.0 and 1.0.");
            }

            Track match = FindClosestMatch(trackText, tracks, out similarity);

            if (match == null || similarity < minimumSimilarity)
            {
                return null;
            }

            return match;
        }

        #endregion

        #region Private Members

        private static double CalculateTrackSimilarity(ParsedTrackName requestedTrack, Track candidate)
        {
            string candidateArtist = Normalize(candidate.Artist);
            string candidateTitle = Normalize(candidate.Title);

            double artistScore = CalculateSimilarity(requestedTrack.Artist, candidateArtist);
            double titleScore = CalculateSimilarity(requestedTrack.Title, candidateTitle);

            if (requestedTrack.HasArtistAndTitle)
            {
                // Title is weighted slightly higher because it is generally
                // more useful for identifying an individual track.
                double separateFieldsScore = (artistScore * 0.40) + (titleScore * 0.60);

                string requestedCombined = requestedTrack.Artist + " " + requestedTrack.Title;

                string candidateCombined = candidateArtist + " " + candidateTitle;

                double combinedScore = CalculateSimilarity(requestedCombined, candidateCombined);

                // Comparing the fields separately is the primary score.
                // The combined comparison helps accommodate parsing differences.
                return (separateFieldsScore * 0.85) + (combinedScore * 0.15);
            }

            // If the input did not contain an artist/title separator, compare
            // it against the title, artist, and combined representation.
            string candidateCombinedText = candidateArtist + " " + candidateTitle;

            double titleOnlyScore = CalculateSimilarity(requestedTrack.Title, candidateTitle);
            double artistOnlyScore = CalculateSimilarity(requestedTrack.Title, candidateArtist);
            double combinedOnlyScore = CalculateSimilarity(requestedTrack.Title, candidateCombinedText);

            return Math.Max(titleOnlyScore, Math.Max(artistOnlyScore, combinedOnlyScore));
        }

        private static ParsedTrackName ParseTrackName(string trackText)
        {
            string normalizedInput = Normalize(trackText);

            // Try space-hyphen-space first to avoid splitting artist or title
            // names that legitimately contain hyphens.
            int separatorIndex = normalizedInput.IndexOf(" - ", StringComparison.Ordinal);

            if (separatorIndex >= 0)
            {
                string artist = normalizedInput.Substring(0, separatorIndex).Trim();
                string title = normalizedInput.Substring(separatorIndex + 3).Trim();

                if (artist.Length > 0 && title.Length > 0)
                {
                    return new ParsedTrackName(artist, title, true);
                }
            }

            // No usable separator was found. Treat the complete string as an
            // unknown field and compare it against all candidate representations.
            return new ParsedTrackName(string.Empty, normalizedInput, false);
        }

        private static double CalculateSimilarity(string first, string second)
        {
            if (string.Equals(first, second, StringComparison.Ordinal))
            {
                return 1.0;
            }

            if (string.IsNullOrEmpty(first) || string.IsNullOrEmpty(second))
            {
                return 0.0;
            }

            int distance = CalculateLevenshteinDistance(first, second);

            int maximumLength = Math.Max(first.Length, second.Length);

            return 1.0 - ((double)distance / maximumLength);
        }

        private static int CalculateLevenshteinDistance(string first, string second)
        {
            if (string.IsNullOrEmpty(first))
            {
                return second == null ? 0 : second.Length;
            }

            if (string.IsNullOrEmpty(second))
            {
                return first.Length;
            }

            // Only two rows are kept, reducing memory usage from O(m*n) to O(n).
            int[] previousRow = new int[second.Length + 1];
            int[] currentRow = new int[second.Length + 1];

            for (int column = 0; column <= second.Length; column++)
            {
                previousRow[column] = column;
            }

            for (int row = 1; row <= first.Length; row++)
            {
                currentRow[0] = row;

                for (int column = 1; column <= second.Length; column++)
                {
                    int substitutionCost = first[row - 1] == second[column - 1] ? 0 : 1;

                    int deletion = previousRow[column] + 1;
                    int insertion = currentRow[column - 1] + 1;
                    int substitution = previousRow[column - 1] + substitutionCost;

                    currentRow[column] = Math.Min(Math.Min(deletion, insertion), substitution);
                }

                int[] temporaryRow = previousRow;
                previousRow = currentRow;
                currentRow = temporaryRow;
            }

            return previousRow[second.Length];
        }

        private static string Normalize(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            // Separate accented characters from their base characters.
            string decomposed = value.Normalize(NormalizationForm.FormD);

            StringBuilder result = new StringBuilder(decomposed.Length);
            bool previousWasSpace = false;

            foreach (char character in decomposed)
            {
                UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(character);

                // Remove accent marks.
                if (category == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                char normalizedCharacter = char.ToLowerInvariant(character);

                if (char.IsLetterOrDigit(normalizedCharacter))
                {
                    result.Append(normalizedCharacter);
                    previousWasSpace = false;
                }
                else
                {
                    // Convert punctuation and repeated whitespace into one space.
                    if (!previousWasSpace && result.Length > 0)
                    {
                        result.Append(' ');
                        previousWasSpace = true;
                    }
                }
            }

            return result.ToString().Trim().Normalize(NormalizationForm.FormC);
        }

        #endregion

    }
}
