using System.Globalization;

namespace PlaylistGenerator
{
    public class ComparisonNode : Node
    {

        private readonly string mField;
        private readonly string mOp;
        private readonly string mExpected;

        public ComparisonNode(string field, string op, string expected)
        {
            mField = field;
            mOp = op;
            mExpected = expected;
        }

        public override bool Evaluate(Track track)
        {
            IList<string> values = track.Get(mField);

            if (mOp == "PRESENT")
            {
                return values.Count != 0;
            }

            if (mOp == "MISSING")
            {
                return values.Count == 0;
            }

            foreach (string actual in values)
            {
                if (mOp == "HAS" && actual.IndexOf(mExpected, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }

                if (mOp == "IS" && string.Equals(actual, mExpected, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                if (mOp == "GREATER" || mOp == "LESS" || mOp == "EQUAL")
                {
                    decimal a, b;

                    if (decimal.TryParse(actual, NumberStyles.Any, CultureInfo.InvariantCulture, out a) &&
                        decimal.TryParse(mExpected, NumberStyles.Any, CultureInfo.InvariantCulture, out b))
                    {
                        if (mOp == "GREATER" && a > b)
                        {
                            return true;
                        }

                        if (mOp == "LESS" && a < b)
                        {
                            return true;
                        }

                        if (mOp == "EQUAL" && a == b)
                        {
                            return true;
                        }
                    }
                    else if (mOp == "EQUAL" && string.Equals(actual, mExpected, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

    }
}
