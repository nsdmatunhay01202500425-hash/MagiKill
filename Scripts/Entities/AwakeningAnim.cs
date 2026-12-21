// MagiKill: Awakening — Procedural Cloth/Scarf Sway, Exhaustion Breathing,
// Spellcasting Finger Articulation & Limb Injury Limp Sway.
public sealed partial class BodyMotion
{
    private float clothPhase, clothLag;

    public void ClothAndHair(Vector3 velocity, float yawRate, float dt, float legInjury = 0)
    {
        float spd = Flat(velocity).Length();
        clothPhase += dt * (2.6f + spd * 1.15f);
        clothLag = Lerp(clothLag, Clamp(spd * .09f, 0, .52f), 1 - Exp(-dt * 8));
        float swingSide = Clamp(yawRate * .06f, -.28f, .28f);

        foreach (string b in new[] { "Cloak_Top", "Cloak_Mid", "Cloak_Bot", "Scarf1_52", "Scarf2_51", "Scarf3_50" })
        {
            if (!ids.TryGetValue(b, out int id)) continue;
            float amp = b.Contains("Bot") || b.Contains("3") ? 1.35f : b.Contains("Mid") || b.Contains("2") ? 1.0f : .55f;
            float rx = clothLag * amp + .055f * amp * Sin(clothPhase + id * .4f);
            float rz = swingSide * amp + .032f * amp * Cos(clothPhase * .7f + id * .3f);
            B.SetBonePoseRotation(id, new Quaternion(Vector3.Right, rx) * new Quaternion(Vector3.Back, rz) * B.GetBonePoseRotation(id));
        }

        // Subtle limp sway when legs are injured
        if (legInjury > .18f && spd > .2f && ids.TryGetValue("Hips", out int hip))
        {
            float limp = Sin(clothPhase * 1.4f) * .095f * legInjury;
            B.SetBonePoseRotation(hip, new Quaternion(Vector3.Back, limp) * B.GetBonePoseRotation(hip));
        }
        model.Sync();
    }

    public void ExhaustionBreath(float phase, float intensity)
    {
        if (intensity <= .01f) return;
        float heave = Sin(phase) * .075f * intensity;
        if (ids.TryGetValue("Chest", out int chest))
            B.SetBonePoseRotation(chest, new Quaternion(Vector3.Right, heave + .06f * intensity) * B.GetBonePoseRotation(chest));
        if (ids.TryGetValue("Head", out int head))
            B.SetBonePoseRotation(head, new Quaternion(Vector3.Right, .05f * intensity - heave * .45f) * B.GetBonePoseRotation(head));
        model.Sync();
    }

    public void PhaseTilt(string bone, Vector3 euler)
    {
        if (!ids.TryGetValue(bone, out int id)) return;
        B.SetBonePoseRotation(id, Basis.FromEuler(euler).GetRotationQuaternion() * B.GetBonePoseRotation(id));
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
