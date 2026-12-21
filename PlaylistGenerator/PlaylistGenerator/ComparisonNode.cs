using System.Globalization;

namespace PlaylistGenerator
{
    public class ComparisonNode : Node
    {

        #region Public Properties

        public string Field
        {
            get
            {
                return mField;
            }
        }

        public string Operator
        {
            get
            {
                return mOp;
            }
        }

        public string Expected
        {
            get
            {
                return mExpected;
            }
        }

        #endregion

        #region Private Properties

        private readonly string mField;
        private readonly string mOp;
        private readonly string mExpected;

        #endregion

        #region Constructor

        public ComparisonNode(string field, string op, string expected)
        {
            mField = field;
            mOp = op;
            mExpected = expected;
        }

        #endregion

        #region Public Members

        public override bool Evaluate(Track track)
        {
            ArgumentNullException.ThrowIfNull(track);

            // Special FEATURES comparison.
            if (mOp == "FEATURES")
            {
                string title = track.Title ?? string.Empty;

                string[] variations =
                {
                    $". {mExpected}",
                    $" {mExpected})",
                    $", {mExpected}, ",
                };

                return variations.Any(v => title.IndexOf(v, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            IList<string> values = track.Get(Enum.Parse<TagType>(mField, ignoreCase: true));

            if (values == null)
            {
                values = new string[0];
            }

            switch (mOp)
            {
                case "PRESENT":
                    return values.Count > 0;

                case "MISSING":
                    return values.Count == 0;

                case "HAS":
                case "IS":
                case "GREATER":
                case "LESS":
                case "EQUAL":
                    return values.Any(actual => Compare(actual));

                default:
                    throw new NotSupportedException("Unsupported comparison operator: " + mOp);
            }
        }

        #endregion

        #region Private Members

        private bool Compare(string actual)
        {
            if (actual == null)
            {
                return false;
            }

            switch (mOp)
            {
                case "HAS":
                    return actual.IndexOf(mExpected, StringComparison.OrdinalIgnoreCase) >= 0;

                case "IS":
                    return string.Equals(actual, mExpected, StringComparison.OrdinalIgnoreCase);

                case "GREATER":
                case "LESS":
                case "EQUAL":
                    return CompareNumeric(actual);

                default:
                    throw new NotSupportedException($"Unsupported comparison operator: {mOp}");
            }
        }

        private bool CompareNumeric(string actual)
        {
            decimal a, b;

            bool actualNumeric = decimal.TryParse(actual, NumberStyles.Any, CultureInfo.InvariantCulture, out a);
            bool expectedNumeric = decimal.TryParse(mExpected, NumberStyles.Any, CultureInfo.InvariantCulture, out b);

            // If either value isn't numeric,
            // EQUAL falls back to string equality.
            if (!actualNumeric || !expectedNumeric)
            {
                if (mOp == "EQUAL")
                {
                    return string.Equals(actual, mExpected, StringComparison.OrdinalIgnoreCase);
                }

                return false;
            }

            switch (mOp)
            {
                case "GREATER":
                    return a > b;

                case "LESS":
                    return a < b;

                case "EQUAL":
                    return a == b;

                default:
                    throw new NotSupportedException($"Unsupported numeric operator: {mOp}");
            }
        }

        #endregion

    }
}
