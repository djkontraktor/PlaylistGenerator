namespace PlaylistGenerator
{
    public class BinaryNode : Node
    {
        private readonly Node mLeft;
        private readonly Node mRight;
        private readonly bool mIsAnd;

        public BinaryNode(Node left, Node right, bool isAnd)
        {
            mLeft = left ?? throw new ArgumentNullException(nameof(left));
            mRight = right ?? throw new ArgumentNullException(nameof(right));
            mIsAnd = isAnd;
        }

        public override bool Evaluate(Track track)
        {
            if (mIsAnd)
            {
                return mLeft.Evaluate(track) && mRight.Evaluate(track);
            }

            return mLeft.Evaluate(track) || mRight.Evaluate(track);
        }
    }
}
