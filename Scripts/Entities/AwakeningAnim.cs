// MagiKill: Awakening — Non-compounding Procedural Pose Overlays
// Uses rest/cached-pose wrapping (same pattern as BodyMotion.Drape) so bones whose
// constant tracks Godot strips (e.g. Chest/Hips in AimRevolver) can never compound.
public sealed partial class BodyMotion
{
    private float limpPhase;
    private readonly Dictionary<int, (Quaternion original, Quaternion applied)> awakeWraps = [];

    private void ApplyOverlay(string bone, Quaternion delta)
    {
        if (!ids.TryGetValue(bone, out int id)) return;
        var q = B.GetBonePoseRotation(id);
        if (awakeWraps.TryGetValue(id, out var last) && q.IsEqualApprox(last.applied))
            q = last.original;
        var next = (delta * q).Normalized();
        B.SetBonePoseRotation(id, next);
        awakeWraps[id] = (q, next);
    }

    public void LimpSway(Vector3 velocity, float dt, float legInjury)
    {
        float spd = Flat(velocity).Length();
        if (legInjury <= .18f || spd <= .2f) return;
        limpPhase += dt * (3.6f + spd * 1.4f);
        float limp = Sin(limpPhase) * .085f * legInjury;
        ApplyOverlay("Hips", new Quaternion(Vector3.Back, limp));
        model.Sync();
    }

    public void ExhaustionBreath(float phase, float intensity)
    {
        if (intensity <= .01f) return;
        float heave = Sin(phase) * .065f * intensity;
        ApplyOverlay("Chest", new Quaternion(Vector3.Right, heave + .045f * intensity));
        ApplyOverlay("Head", new Quaternion(Vector3.Right, .035f * intensity - heave * .45f));
        model.Sync();
    }

    public void PhaseTilt(string bone, Vector3 euler)
    {
        ApplyOverlay(bone, Basis.FromEuler(euler).GetRotationQuaternion());
        model.Sync();
    }

    public void CastFingers(float time)
    {
        if (role is not (Role.Assassin or Role.Crimson)) return;
        foreach (string s in new[] { "L", "R" })
        {
            bool left = s == "L";
            var axis = V(0, -.391f, .921f).Normalized() * (left ? 1 : -1);
            for (int i = 0; i < digits.Length; i++)
                for (int j = 1; j <= 3; j++)
                {
                    if (!ids.TryGetValue(digits[i] + j + "_" + s, out int id)) continue;
                    float wave = .34f + .26f * Sin(time * 9.5f + i * .72f + (left ? 0 : 1.1f));
                    float bend = i == 4 ? -wave * .55f : wave * (j == 1 ? .55f : .95f);
                    B.SetBonePoseRotation(id, new Quaternion(axis, bend));
                }
        }
        model.Sync();
    }
}
