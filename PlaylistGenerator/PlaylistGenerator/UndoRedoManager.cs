namespace PlaylistGenerator
{
    public class UndoRedoManager<T>
    {

        #region Public Properties

        public bool CanUndo
        {
            get
            {
                return mPosition > 0;
            }
        }

        public bool CanRedo
        {
            get
            {
                return mPosition < mHistory.Count - 1;
            }
        }

        #endregion

        #region Private Properties

        private readonly List<T> mHistory = new List<T>();
        private readonly Func<T, T> mClone;
        private readonly int mMaxHistory;
        private int mPosition = -1;

        #endregion

        #region Constructor

        public UndoRedoManager(Func<T, T> clone, int maxHistory = 100)
        {
            mClone = clone;
            mMaxHistory = Math.Max(1, maxHistory);
        }

        #endregion

        #region Public Members

        public void SaveState(T state)
        {
            // Discard redo history if we're not at the latest state.
            if (mPosition < mHistory.Count - 1)
            {
                mHistory.RemoveRange(mPosition + 1, mHistory.Count - mPosition - 1);
            }

            // Save a deep copy.
            mHistory.Add(mClone(state));

            // Enforce history limit.
            if (mHistory.Count > mMaxHistory)
            {
                mHistory.RemoveAt(0);
            }

            mPosition = mHistory.Count - 1;
        }

        public T Undo()
        {
            if (!CanUndo)
            {
                return default;
            }

            mPosition--;

            return mClone(mHistory[mPosition]);
        }

        public T Redo()
        {
            if (!CanRedo)
            {
                return default;
            }

            mPosition++;

            return mClone(mHistory[mPosition]);
        }

        public void Clear()
        {
            mHistory.Clear();
            mPosition = -1;
        }

        #endregion

    }
}
