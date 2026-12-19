// Movement curves are differentiated before MoveAndSlide. The collision body
// owns displacement, while the pelvis track carries local weight transfer.
public static class Motion
{
    public static float AttackRate(string clip) => clip switch
    {
        "MartialCombo" or "LiverStrike" or "SpinningBackfist" or "SupermanPunch" or
        "FlyingKnee" or "Roundhouse" or "SpinKickCombo" or "SpearThrustCombo" => 1.22f,
        "TeleportPunch" or "EnhancedMagicPunch" => 1.14f,
        _ => 1
    };
    public static float Distance(string move, float t)
    {
        float Push(float lo, float hi) => SmoothStep(lo, hi, t);
        return move switch
        {
            "SwordSlash" => .46f * Push(.12f, .56f),
            "Backhand" => .41f * Push(.16f, .62f),
            "ComboFinish" => .7f * Push(.15f, .54f),
            "HeavyCleave" => .68f * Push(.23f, .55f),
            "Riposte" => .52f * Push(.16f, .46f),
            "DodgeRoll" => .84f * t + 3.32f * Push(.04f, .54f),
            "Attack4_ThrustLunge" => 3.08f * Push(.38f, .66f),
            "TeleportPunch" => .6f * Push(.39f, .54f),
            "SpearThrustCombo" => 1.34f * Push(.15f, .36f),
            "SwiftArts" => .24f * Push(.08f,.22f) + .25f * Push(.32f,.54f) + .4f * Push(.71f,.88f),
            "BiteLaunch" => 4.6f * Push(.055f,.39f),
            "ForgeGreatsword" => 1.05f*Push(.44f,1.43f),
            "SwordTrinity" or "SpearTrinity" => .35f*Push(.19f,.46f)+.27f*Push(.76f,.95f)+.88f*Push(1.24f,1.48f),
            "SpearFlurry" => .23f*Push(.06f,.22f)+.46f*Push(1.23f,1.43f),
            "Attack5_Eclipse" => .52f*Push(.27f,.55f)+.45f*Push(.85f,1.07f)+1.1f*Push(1.44f,1.86f),
            "AstralCleave" => 1.1f * Push(.27f,.58f),
            "BayonetStab" => 1.25f * Push(.18f, .43f),
            "Attack2_LungingCleave" => 2.32f * Push(.29f, .58f),
            "Plunge Attack" => 4.96f * Push(1.13f, 2.05f),
            "Attack3_OverheadSlam" => -.18f * Push(0, .24f) + .58f * Push(.74f, .96f),
            "Attack1_HeavySlash" => .32f * Push(.29f, .61f),
            "MartialCombo" => .14f * Push(.06f, .24f) + .17f * Push(.35f, .51f) + .092f * Push(.69f, .84f),
            "LiverStrike" => .28f * Push(.18f, .42f),
            "Roundhouse" => .16f * Push(.10f, .29f),
            "SpinningBackfist" => .28f * Push(.18f, .61f),
            "FlyingKnee" => 1.29f * Push(.16f, .55f),
            "SupermanPunch" => 1.76f * Push(.22f, .71f),
            "EnhancedMagicPunch" => .54f * Push(.39f, .61f),
            _ => 0
        };
    }
    public static float Speed(string name, float before, float after, float dt) =>
        dt <= 0 ? 0 : (Distance(name, after) - Distance(name, before)) / dt;
    public static string Reaction(Node3D actor, Vector3 incoming)
    {
        var v = actor.GlobalBasis.Inverse() * incoming;
        if (Abs(v.X) > Abs(v.Z)) return v.X > 0 ? "HitLeft" : "HitRight";
        return v.Z >= 0 ? "HitFront" : "HitBack";
    }
}

// Pose corrections run after animation sampling and before socket events.
public sealed class BodyMotion
{
    private readonly CharacterModel model;
    private readonly Role role;
    private Skeleton3D B => model.Bones;
    private readonly Dictionary<string, int> ids = [];
    private readonly Vector3[] planted = new Vector3[2];
    private readonly bool[] pinned = new bool[2];
    private float brake, bank, lastYaw;
    private bool moving, haveYaw;
    public bool FlatStage;
    public BodyMotion(CharacterModel model, Role role)
    {
        this.model = model; this.role = role;
        for (int i = 0; i < B.GetBoneCount(); i++) ids[B.GetBoneName(i)] = i;
    }
    private float phase, stride, turnLeft, takeoff;
    private Vector3 heading;
    private string pivot = "TurnLeft";
    private readonly Vector3[] lastPlant = new Vector3[2];
    public bool InStance(int foot) => pinned[foot];
    public void Travel(Node3D root, Vector3 velocity, float dt, bool aim = false)
    {
        var local = root.GlobalBasis.Inverse() * Flat(velocity);
        float speed = local.Length();
        float yaw = root.GlobalRotation.Y;
        float turn = haveYaw && dt > 0 ? AngleDifference(lastYaw, yaw) / dt : 0;
        haveYaw = true; lastYaw = yaw;
        turnLeft -= dt;
        if (speed < .16f)
        {
            if (moving) brake = model.Length("Brake");
            moving = false; brake -= dt;
            if (Abs(turn) > 1.35f && turnLeft <= 0 && !aim)
            {
                pivot = turn > 0 ? "TurnLeft" : "TurnRight";
                turnLeft = model.Length(pivot);
                model.Play(pivot, 0, 1, true);
            }
            model.Play(aim ? "AimRevolver" : turnLeft > 0 ? pivot : brake > 0 ? "Brake" : "Idle", dt);
        }
        else
        {
            if (!moving)
            {
                phase = local.X > .1f ? .5f : 0;
                takeoff = 0; Array.Clear(pinned);
            }
            takeoff = Min(.22f, takeoff + dt);
            moving = true; brake = turnLeft = 0;
            heading = Flat(velocity).Normalized();
            float x = Abs(local.X), z = Abs(local.Z);
            string name = x > z * 2.4142f ? (local.X < 0 ? "StrafeLeft" : "StrafeRight") :
                x > z * .4142f ? (local.Z < 0 ? "Forward" : "Back") + (local.X < 0 ? "Left" : "Right") :
                local.Z > 0 ? "Retreat" : role switch
                {
                    Role.Assassin or Role.Soldier or Role.Crimson => "Run",
                    Role.Revenant => speed < 2.7f ? "GuardStep" : "Run",
                    Role.Demon => "Run",
                    Role.Scourger => speed > 5 ? "Bound" : "Walk",
                    _ => "Walk"
                };
            if (role == Role.Demon && local.X > .9f && name == "StrafeRight" && local.Z < -.45f) name = "HoverTurn";
            stride = name switch
            {
                "Bound" => 3.7f,
                "Run" => role == Role.Soldier ? 2.31f : role == Role.Revenant ? 2.16f : 2.72f,
                "Walk" when role == Role.Scourger => 5.3f,
                "Walk" when role == Role.Varkhen => 1.89f,
                "Walk" when role == Role.Soldier => 1.53f,
                "Walk" => 1.65f,
                "GuardStep" => 1.42f,
                _ => Clamp(.92f + speed * .26f, 1.15f, 2.45f)
            };
            float rate = Clamp(speed * model.Length(name) / stride, .48f, 2.85f);
            stride = speed * model.Length(name) / rate;
            model.Play(name, dt, rate, startPhase: phase);
            phase = PosMod(phase + dt * rate / model.Length(name), 1);
        }
        bank = Lerp(bank, Clamp(.024f * turn * Min(speed, 3), -.25f, .25f), 1 - Exp(-dt * 10));
        if (ids.TryGetValue("Spine", out int spine))
            B.SetBonePoseRotation(spine, new Quaternion(Vector3.Back, bank) * B.GetBonePoseRotation(spine));
        if (moving && ids.TryGetValue("Hips", out int hip) && role != Role.Demon)
        {
            float launch = Sin(Pi * takeoff / .22f);
            var pos = B.GetBonePosePosition(hip);
            float baseHeight = B.GetBoneRest(hip).Origin.Y;
            pos.Y = baseHeight - (role == Role.Revenant ? .131f : .092f) + .48f * (pos.Y - baseHeight + .055f) - launch * .047f;
            B.SetBonePosePosition(hip, pos);
            B.SetBonePoseRotation(spine, new Quaternion(Vector3.Right, .17f * launch) * B.GetBonePoseRotation(spine));
        }
        if (aim && speed > .16f && role == Role.Assassin)
        {
            // Keep the lower-body stride while aiming through a sidestep.
            B.SetBonePoseRotation(ids["UpperArm_R"], Basis.FromEuler(V(-1.49f, .19f, 0)).GetRotationQuaternion());
            B.SetBonePoseRotation(ids["Forearm_R"], new Quaternion(Vector3.Right, -.11f));
        }
        Finish(dt, true);
    }
    private Vector3 Joint(int i) => B.GetBoneGlobalPose(i).Origin;
    private void Swing(int bone, Vector3 from, Vector3 to, float weight)
    {
        if (from.LengthSquared() < .000001f || to.LengthSquared() < .000001f) return;
        var parent = B.GetBoneGlobalPose(B.GetBoneParent(bone)).Basis.Orthonormalized().GetRotationQuaternion();
        var arc = new Quaternion(from.Normalized(), to.Normalized());
        var q = B.GetBonePoseRotation(bone);
        B.SetBonePoseRotation(bone, q.Slerp((parent.Inverse() * arc * parent * q).Normalized(), weight).Normalized());
    }
    // Analytic two-link solve with a pole hint. Preserve authored segment lengths.
    private void Solve(string upper, string lower, string end, Vector3 target, Vector3 pole, float weight, Vector3? ankle = null)
    {
        int a = ids[upper], b = ids[lower], c = ids[end];
        var origin = Joint(a); var elbow = Joint(b); Vector3 End() => ankle.HasValue ? B.GetBoneGlobalPose(b) * ankle.Value : Joint(c);
        var wrist = End();
        float l = origin.DistanceTo(elbow), r = elbow.DistanceTo(wrist);
        var delta = target - origin; if (delta.Length() < .001f || Min(l, r) < .005f) return;
        var axis = delta.Normalized();
        float d = Clamp(delta.Length(), Abs(l - r) + .003f, l + r - .001f);
        float x = (d * d + l * l - r * r) / (2 * d);
        var up = (pole - axis * pole.Dot(axis)).Normalized();
        if (up.IsZeroApprox()) return;
        var desired = origin + axis * x + up * Sqrt(Max(0, l * l - x * x));
        Swing(a, elbow - origin, desired - origin, weight);
        elbow = Joint(b); Swing(b, End() - elbow, target - elbow, weight);
    }
    // A stance is a fixed world anchor. During swing the old footprint is
    // carried into a predicted landing, so a change of heading preserves phase.
    private void Feet()
    {
        var root = model.Body.GetParent<Node3D>();
        var side = root.GlobalBasis.X; var front = -root.GlobalBasis.Z;
        bool soldier = role == Role.Soldier, rifle = role == Role.Marksman;
        bool simple = !soldier && !rifle;
        float height = role switch { Role.Assassin => .09f, Role.Soldier => .123f, Role.Marksman => .13f, _ => .105f };
        // Half the heel separation. Keep a narrow running track and leave room
        // for the trailing boot to pass behind the lead boot on lateral steps.
        float lateral = heading.Dot(side);
        float span = role switch
        {
            Role.Varkhen => .119f, Role.Marksman => .094f, Role.Soldier => .105f,
            Role.Revenant => model.Clip == "GuardStep" ? .109f : .086f, _ => .074f
        };
        span += .034f * lateral * lateral;
        // A walking foot stays low until the other heel approaches. Faster
        // strides have a longer airborne phase and more pronounced heel lift.
        float support = Clamp((simple ? .592f : .55f) / stride, .21f, .52f);
        float travel = stride * support;
        for (int i = 0; i < 2; i++)
        {
            bool right = i == 0;
            string s = right ? "R" : "L";
            float sign = right ? 1 : -1;
            string thigh = simple ? "Thigh_" + s : rifle ? right ? "thigh.R_14" : "thigh.L_6" : right ? "Thigh.R_25" : "Thigh.L_17";
            string shin = simple ? "Shin_" + s : rifle ? right ? "lowerleg.R_12" : "lowerleg.L_4" : right ? "Lower Leg.R_22" : "Lower Leg.L_14";
            string end = simple ? "Foot_" + s : rifle ? right ? "foot.R_11" : "foot.L_3" : right ? "LegIK.r_90" : "LegIK.l_93";
            int foot = ids[end];
            float u = PosMod(phase + (right ? .5f : 0), 1);
            float offset = role switch { Role.Revenant => -.089f * sign, Role.Marksman => -.29f, Role.Soldier => -.28f - sign * .062f, _ => 0 };
            offset -= sign * lateral * .078f;
            var center = root.GlobalPosition + side * (span * sign + (soldier ? -.24f : 0)) + front * offset;
            var goal = center + heading * (travel * .5f);
            float swing = Clamp((u - support) / (1 - support), 0, 1);
            if (u < support)
            {
                if (!pinned[i] || Flat(planted[i] - center).Length() > .79f)
                    planted[i] = goal - heading * (u * stride);
                pinned[i] = true; goal = lastPlant[i] = planted[i];
            }
            else
            {
                pinned[i] = false;
                if (takeoff <= .04f || lastPlant[i].DistanceTo(center) > 2.4f)
                    lastPlant[i] = center - heading * (travel * .5f);
                float lift = Sin(Pi * swing);
                var landing = goal + heading * (stride * (1 - u));
                goal = lastPlant[i].Lerp(landing, SmoothStep(0, 1, swing)) + side * (sign * .011f * lift);
                // Open the trailing leg on a sprint without crossing the shins on a strafe.
                goal -= front * (.17f * Max(0, heading.Dot(front)) * lift * (1 - swing));
            }
            float release = SmoothStep(1.45f, 3.4f, stride);
            float roll = Lerp(.13f, .01f, release);
            float arc = Sin(Pi * Clamp((swing - roll) / (1 - 2 * roll), 0, 1));
            float rise = role switch { Role.Varkhen => .119f, Role.Soldier => right ? .085f : .126f,
                Role.Marksman => .098f, _ => Clamp(.084f * stride, .108f, .236f) };
            goal.Y = (FlatStage ? root.GlobalPosition.Y : PlainsGenerator.Ground(goal.X, goal.Z)) + height + rise * arc * arc;
            var pole = B.GlobalBasis.Inverse() * (front + side * (sign * (simple ? .04f : .083f)));
            var old = B.GetBoneGlobalPose(foot).Basis.Orthonormalized();
            if (soldier)
            {
                // Foot controllers on this rig are siblings of the pelvis.
                int low = ids[shin];
                var offsetRest = B.GetBoneGlobalRest(low).AffineInverse() * B.GetBoneGlobalRest(foot).Origin;
                Solve(thigh, shin, end, B.ToLocal(goal), pole, 1, offsetRest);
                var tr = B.GetBoneGlobalPose(foot); tr.Origin = B.ToLocal(goal); B.SetBoneGlobalPose(foot, tr);
            }
            else Solve(thigh, shin, end, B.ToLocal(goal), pole, 1);
            var parent = B.GetBoneGlobalPose(B.GetBoneParent(foot)).Basis.Orthonormalized();
            float pitch = .51f * Sin(Tau * swing) * arc;
            // Rifle walk keys include large ankle rotations. Rebuild relative
            // to the resting sole so the leg solver cannot twist a planted boot.
            var wanted = rifle ? new Basis(Vector3.Right, pitch * .58f) * B.GetBoneGlobalRest(foot).Basis.Orthonormalized()
                : simple ? Basis.FromEuler(V(pitch, -.055f * sign, 0)) : old;
            B.SetBonePoseRotation(foot, (parent.Inverse() * wanted).GetRotationQuaternion());
        }
    }
    public void Finish(float dt, bool travel = false)
    {
        if (!travel) { moving = false; brake = turnLeft = 0; haveYaw = false; bank = 0; }
        var clip = model.Clip;
        if (travel && moving && role is not (Role.Demon or Role.Scourger)) Feet();
        else Array.Clear(pinned);
        if (role is Role.Assassin or Role.Varkhen or Role.Revenant)
        {
            if (role == Role.Varkhen && clip is "Attack3_OverheadSlam" or "Attack1_HeavySlash")
            {
                float u = (float)model.Player.CurrentAnimationPosition / model.Length(clip);
                float grip = SmoothStep(.03f, .21f, u) * (1 - SmoothStep(.74f, .98f, u));
                var hand = B.GetBoneGlobalPose(ids["Hand_R"]);
                var target = hand * V(-.016f, .07f, 0);
                Solve("UpperArm_L", "Forearm_L", "Hand_L", target, V(.8f, -.4f, -.28f), grip);
            }
            if (role == Role.Assassin && clip is "Reload" or "AimRevolver" or "ShootRecoil")
            {
                var target = Joint(ids["Hand_R"]) + V(.08f, -.062f, .022f);
                Solve("UpperArm_L", "Forearm_L", "Hand_L", target, V(.6f, -1, 0), clip == "Reload" ? .97f : .86f);
            }
        }
        model.Sync();
    }
}
