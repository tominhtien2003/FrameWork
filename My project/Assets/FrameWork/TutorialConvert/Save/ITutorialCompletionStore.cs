namespace FrameWork
{
    public interface ITutorialCompletionStore
    {
        bool IsCompleted(string sequenceID);
        void MarkCompleted(string sequenceID);
    }
}
