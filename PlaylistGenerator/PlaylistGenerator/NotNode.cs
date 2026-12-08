namespace PlaylistGenerator
{
    public class NotNode : Node
    {
        private readonly Node mChild;

        public NotNode(Node child)
        {
            mChild = child;
        }

        public override bool Evaluate(Track track)
        {
            return !mChild.Evaluate(track);
        }
    }
}
