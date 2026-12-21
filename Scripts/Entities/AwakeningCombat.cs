// MagiKill: Awakening — Advanced Sword Combat (no weapon binding)
// Directional openers, Half-Swording, Momentum-Based Damage, Limb Injuries & Midair Aura Step.
public partial class PlayerController
{
    public bool HalfSwording { get; private set; }
    public float LegInjury { get; private set; }
    public float ArmInjury { get; private set; }
    public float MomentumBonus { get; private set; } = 1;
    public bool SpellCompressed { get; internal set; }
    public bool AirStepReady { get; internal set; } = true;
    private float prevYawAwake, yawRateAwake, exhaustBreath;
    private Vector3 lastMoveDirLocal;

    internal void AwakeningReset()
    {
        HalfSwording = false;
        LegInjury = 0;
        ArmInjury = 0;
        MomentumBonus = 1;
        SpellCompressed = false;
        AirStepReady = true;
        exhaustBreath = 0;
        ClearPhantomArsenal();
    }

    internal void HealInjuries()
    {
        LegInjury = 0;
        ArmInjury = 0;
        Hp = MaxHp;
        Stamina = 100;
        Mana = 100;
        Aura.Refill();
        Posture = 100;
        SpellCompressed = false;
    }

    internal bool TryMidairAuraStep()
    {
        float ground = rig.MotionRig.FlatStage ? 0 : PlainsGenerator.Ground(Position.X, Position.Z);
        if (IsOnFloor() || Position.Y <= ground + .35f || airborne > 0 || InFlight || !AirStepReady) return false;
        if (!keys.Contains(Key.Space) || roll > 0 || stun > 0 || Broken > 0 || Aura.Energy < 10) return false;
        AirStepReady = false;
        keys.Remove(Key.Space);
        Aura.Pay(10);
        Velocity = new Vector3(Velocity.X, 9.4f, Velocity.Z);
        game.Fx.AuraFoothold(Position - Y(.05f));
        game.Sound.Play(Cue.Blink, .7f);
        game.Message("AURA STEP", .55f);
        return true;
    }

    internal void AwakeningTick(float dt, Vector3 moveInput)
    {
        yawRateAwake = Abs(AngleDifference(prevYawAwake, yaw)) / Max(dt, 1e-4f);
        prevYawAwake = yaw;
        lastMoveDirLocal = moveInput.IsZeroApprox() ? Vector3.Zero : GlobalBasis.Inverse() * moveInput;

        // Toggle Half-Swording with Z in pure sword mode (Dual mode uses Z to reload offhand)
        if (!Gunner && !Dual && keys.Contains(Key.Z))
        {
            HalfSwording = !HalfSwording;
            game.Sound.Play(Cue.Click, HalfSwording ? 1.15f : .85f);
            game.Message(HalfSwording ? "HALF-SWORD  •  Armor-Piercing" : "STANDARD GRIP", .95f);
        }
        if ((Gunner || Dual) && HalfSwording) HalfSwording = false;

        // Live momentum multiplier (speed + falling + spin)
        float spd = Flat(GetRealVelocity()).Length();
        float fallSpd = Max(0, -Velocity.Y);
        float spin = Clamp(yawRateAwake / 6.5f, 0, 1);
        float bonus = Clamp(spd * .045f + fallSpd * .035f + spin * .22f, 0, .55f);
        MomentumBonus = Lerp(MomentumBonus, 1 + bonus, 1 - Exp(-dt * 9));

        // Limb injuries gradually recover when not taking damage
        float healRate = (lastWound <= 0 ? .028f : .004f) * (Aura.Body > 0 ? 1.8f : 1);
        LegInjury = Max(0, LegInjury - dt * healRate);
        ArmInjury = Max(0, ArmInjury - dt * healRate);

        if (IsOnFloor()) AirStepReady = true;
    }

    // Runs AFTER rig.Hero() and SwordPose() so procedural overlays are actually visible and never overwritten.
    internal void AwakeningPose(float dt, Vector3 velocity)
    {
        // Half-sword offhand slide onto blade
        if (HalfSwording && !Gunner && !Dual && roll <= 0 && stun <= 0 && rig.Sword.Visible)
        {
            var gripMid = rig.BladeBase.Lerp(rig.Tip, .36f);
            rig.MotionRig.AimOffhand(gripMid, false);
        }

        // Subtle limp sway when legs are injured
        rig.MotionRig.LimpSway(velocity, dt, LegInjury);

        // Combat exhaustion heavier breathing when stamina or HP is low (uses safe overlay wrapping)
        if (Stamina < 28 || Hp < 35)
        {
            exhaustBreath += dt * (Stamina < 15 ? 5.6f : 3.9f);
            rig.MotionRig.ExhaustionBreath(exhaustBreath, Clamp(Max((28 - Stamina) / 28f, (35 - Hp) / 35f), 0, 1));
        }
        else exhaustBreath = 0;
    }

    internal string DirectionalCut(string defaultClip)
    {
        if (lastMoveDirLocal.LengthSquared() < .04f) return defaultClip;
        if (Abs(lastMoveDirLocal.X) > Abs(lastMoveDirLocal.Z) * 1.15f)
            return lastMoveDirLocal.X < 0 ? "Backhand" : "SwordSlash";
        return lastMoveDirLocal.Z < 0 ? "StepThrust" : "RisingCut";
    }

    internal void ApplyLimbInjury(float damage, AttackLine? line = null)
    {
        if (damage < 14 || (Practice && !Mortal)) return;
        float sev = Clamp(damage / 140f, .06f, .28f);
        bool legHit = line == AttackLine.Low || (line == null && LegInjury < ArmInjury);
        if (legHit)
        {
            LegInjury = Min(1, LegInjury + sev);
            if (LegInjury > .55f) game.Message("LEG INJURED  •  Slower Movement", .9f);
        }
        else
        {
            ArmInjury = Min(1, ArmInjury + sev);
            if (ArmInjury > .55f) game.Message("ARM INJURED  •  Weakened Strikes", .9f);
        }
    }

    internal float SpeedInjuryMult => 1f - LegInjury * .35f;
    internal float PowerInjuryMult => 1f - ArmInjury * .30f;
}

public partial class EnemyKnight
{
    public float LegInjury { get; private set; }
    public float ArmInjury { get; private set; }

    internal void InflictLimbInjury(float damage, Vector3 hitPoint)
    {
        if (!Alive || damage < 12) return;
        float relY = (hitPoint.Y - Position.Y) / Max(capsule.Height, .5f);
        float sev = Clamp(damage / (MaxHp * .48f), .05f, .32f);
        if (relY < .48f) LegInjury = Min(1, LegInjury + sev);
        else ArmInjury = Min(1, ArmInjury + sev);
    }

    internal void TickInjuries(float dt)
    {
        LegInjury = Max(0, LegInjury - dt * .018f);
        ArmInjury = Max(0, ArmInjury - dt * .018f);
    }
}
