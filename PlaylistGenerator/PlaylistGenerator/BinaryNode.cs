namespace PlaylistGenerator
{
    public class BinaryNode : Node
    {
        private readonly Node mLeft;
        private readonly Node mRight;
        private readonly bool mIsAnd;

        public BinaryNode(Node left, Node right, bool isAnd)
        {
            mLeft = left;
            mRight = right;
            isAnd = isAnd;
        }

        public override bool Evaluate(Track track)
        {
            return mIsAnd ? mLeft.Evaluate(track) && mRight.Evaluate(track) : mLeft.Evaluate(track) || mRight.Evaluate(track);
        }
    }
}
