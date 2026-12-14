namespace PlaylistGenerator
{
    public class BinaryNode : Node
    {

        #region Public Properties

        public Node Left
        {
            get
            {
                return mLeft;
            }
        }

        public Node Right
        {
            get
            {
                return mRight;
            }
        }

        public BooleanOperator Operator
        {
            get
            {
                return mIsAnd ? BooleanOperator.And : BooleanOperator.Or;
            }
        }

        #endregion

        #region Private Properties

        private readonly Node mLeft;
        private readonly Node mRight;
        private readonly bool mIsAnd;

        #endregion

        #region Constructor

        public BinaryNode(Node left, Node right, bool isAnd)
        {
            mLeft = left ?? throw new ArgumentNullException(nameof(left));
            mRight = right ?? throw new ArgumentNullException(nameof(right));
            mIsAnd = isAnd;
        }

        #endregion

        #region Public Members

        public override bool Evaluate(Track track)
        {
            if (mIsAnd)
            {
                return mLeft.Evaluate(track) && mRight.Evaluate(track);
            }

            return mLeft.Evaluate(track) || mRight.Evaluate(track);
        }

        #endregion

    }
}
