namespace CareerQuest
{
    // One score per manager and scene visit; every hit and accepted bow counts once.
    public sealed class ManagerImpression
    {
        public int Score { get; private set; }
        public void RecordChairHit() => Score--;
        public bool ReceiveBow() => ++Score >= 0;
    }
}
