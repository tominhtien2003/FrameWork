namespace FrameWork.Tests
{
    public sealed class TickProbeBrain : BotBrain
    {
        public int ThinkCount { get; private set; }
        protected override void OnThink(float deltaTime) => ThinkCount++;
    }
}
