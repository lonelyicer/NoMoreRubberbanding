namespace NoMoreRubberbanding;

internal sealed class ObserverPoseBuffer
{
    private const int Capacity = 6;
    private const double MaxBlendGap = 0.25;
    private const float MaxBlendDistance = 8f;
    private readonly List<(double Time, MovementSample Pose)> _frames = new(Capacity);
    private LimbPose[] _blendLimbs = [];

    public double? LastReceivedAt => _frames.Count == 0 ? null : _frames[^1].Time;
    public void Clear() => _frames.Clear();

    public bool Push(MovementSample pose, double now)
    {
        if (_frames.Count > 0)
        {
            var last = _frames[^1];
            if (!MovementPolicy.MoreRecent(pose.Sequence, last.Pose.Sequence)) { return false; }
            if (now - last.Time > MaxBlendGap || !CanBlend(last.Pose, pose)) { Clear(); }
            else if (now == last.Time) { _frames.RemoveAt(_frames.Count - 1); }
        }
        if (_frames.Count == Capacity) { _frames.RemoveAt(0); }
        _frames.Add((now, pose));
        return true;
    }

    public MovementSample? At(double time)
    {
        if (_frames.Count == 0) { return null; }
        if (time >= _frames[^1].Time) { return _frames[^1].Pose; }
        if (time <= _frames[0].Time) { return _frames[0].Pose; }
        for (var i = 1; i < _frames.Count; i++)
        {
            var b = _frames[i];
            if (time >= b.Time) { continue; }
            var a = _frames[i - 1];
            return Blend(a.Pose, b.Pose, (float)((time - a.Time) / (b.Time - a.Time)));
        }
        return _frames[^1].Pose;
    }

    private static bool CanBlend(MovementSample a, MovementSample b)
    {
        if (a.SubmarineId != b.SubmarineId || a.HullId != b.HullId || a.ColliderIndex != b.ColliderIndex ||
            a.ColliderEnabled != b.ColliderEnabled || a.FixedRotation != b.FixedRotation || a.Ragdolled != b.Ragdolled ||
            Vector2.DistanceSquared(a.Position, b.Position) > MaxBlendDistance * MaxBlendDistance ||
            a.Limbs is not { } left || b.Limbs is not { } right || left.Length != right.Length) { return false; }
        for (var i = 0; i < left.Length; i++) { if (left[i].Index != right[i].Index) { return false; } }
        return true;
    }

    private static float BlendAngle(float a, float b, float t) => MathHelper.WrapAngle(a + MathHelper.WrapAngle(b - a) * t);

    private MovementSample Blend(MovementSample a, MovementSample b, float t)
    {
        var left = a.Limbs!;
        var right = b.Limbs!;
        if (_blendLimbs.Length != left.Length) { _blendLimbs = new LimbPose[left.Length]; }
        for (var i = 0; i < left.Length; i++)
        {
            var x = left[i]; var y = right[i];
            _blendLimbs[i] = new LimbPose(x.Index, Vector2.Lerp(x.Offset, y.Offset, t), Vector2.Lerp(x.Velocity, y.Velocity, t),
                BlendAngle(x.Rotation, y.Rotation, t), MathHelper.Lerp(x.AngularVelocity, y.AngularVelocity, t));
        }
        return a with
        {
            Position = Vector2.Lerp(a.Position, b.Position, t), Velocity = Vector2.Lerp(a.Velocity, b.Velocity, t),
            TargetMovement = Vector2.Lerp(a.TargetMovement, b.TargetMovement, t), Rotation = BlendAngle(a.Rotation, b.Rotation, t),
            AngularVelocity = MathHelper.Lerp(a.AngularVelocity, b.AngularVelocity, t), Limbs = _blendLimbs
        };
    }
}
