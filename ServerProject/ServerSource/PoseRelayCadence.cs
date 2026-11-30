namespace NoMoreRubberbanding;

internal struct PoseRelayCadence
{
    private uint? _observerSequence, _ownerSequence;
    private double _nextObserverPose;

    public (bool Observers, bool Owner) Take(uint sequence, double now, bool remoteOwner)
    {
        var observers = _observerSequence != sequence && now >= _nextObserverPose;
        var owner = remoteOwner && _ownerSequence != sequence;
        if (observers)
        {
            _observerSequence = sequence;
            _nextObserverPose = now + MovementPolicy.ObserverPoseInterval;
        }
        if (owner) { _ownerSequence = sequence; }
        return (observers, owner);
    }
}
