// A fresh press can catch one hit. Releasing ends sustained guard, but
// the tap still has its full timing window. Holding cannot re-arm a deflect.
public sealed class ParrySystem
{
    private float window;
    public bool Held { get; private set; }
    public bool Open => window > 0;
    public float Remaining=>window;
    public bool Active => Held || Open;
    public void Raise()
    {
        if (!Held) window = .19f;
        Held = true;
    }
    public void Release() => Held = false;
    public void Reset() { Held = false; window = 0; }
    public void Tick(float dt) => window = Max(0, window - dt);
    public void Consume() => window = 0;
}

public partial class PlayerController
{
    public float Posture { get; private set; } = 100;
    private float quiet, shake, shakeTime;
    private bool guardHeld, nextLeft=true;
    private string? guardClip;
    public string GuardFeedback => guardClip switch
    {
        string c when c.StartsWith("Deflect") => "DEFLECT",
        string b when b.StartsWith("Block") => "BLOCK",
        _ => Parry.Active ? "GUARD" : "POSTURE"
    };
    private float guardTime,chainHeat,chainWait;
    private Vector3 guardTip;
    private void ReactToContact(bool perfect,Vector3 incoming,float strength, AttackLine line)
    {
        float side=incoming.Dot(Forward.Cross(Vector3.Up));
        bool leftward=Abs(side)<.32f ? nextLeft : side>0;
        if(perfect)nextLeft=!leftward;
        if(line is AttackLine.Right or AttackLine.Left) leftward=line==AttackLine.Left;
        guardClip=Response(line,perfect,leftward,strength);
        cameraRoll=(leftward?1:-1)*(perfect?.017f:.023f);
        chainHeat=perfect && chainWait>0 ? Min(6,chainHeat+1) : 0;
        chainWait=perfect?.61f:0;
        guardTime=rig.Model.Length(guardClip);
        guardTip=rig.Tip;
        rig.Model.Play(guardClip,0,1,true);
    }
    internal static string Response(AttackLine line,bool perfect,bool left,float force)
    {
        if (perfect) return line switch {
            AttackLine.Overhead=>"DeflectHigh",AttackLine.Low=>"DeflectLow",
            AttackLine.Thrust=>"DeflectPoint",AttackLine.Rising=>"DeflectRip",
            _=>left?"DeflectLeft":"DeflectRight"
        };
        return line switch {
            AttackLine.Overhead=>"BlockHigh",AttackLine.Thrust=>"BlockPoint",
            AttackLine.Left=>"BlockLeft",AttackLine.Right=>"BlockRight",
            _=>force>=16?"BlockGlance":"BlockRecoil"
        };
    }
    private void ClearGuardMotion() { guardClip=null; guardTime=0; }
    private void BladeResponse(float dt)
    {
        if(guardClip==null)return;
        if(guardClip.StartsWith("Deflect") && guardTime>.092f)
            game.Fx.Slash(guardTip,rig.Tip,rig.BladeBase,false,"ffb347");
        guardTip=rig.Tip;
        if((guardTime-=dt)<=0) ClearGuardMotion();
    }
    public void Shake(float amplitude)
    {
        shake = Max(shake,amplitude);
        shakeTime = 0;
    }
    private void GuardTick(float dt)
    {
        chainWait-=dt; Parry.Tick(dt);
        shakeTime += dt;
        Camera.HOffset = shake * Sin(shakeTime * 103);
        Camera.VOffset = shake * Cos(shakeTime * 151);
        shake *= Exp(-dt*12);
        if ((quiet -= dt) <= 0 && Broken <= 0 && Grappler == null)
            Posture = Min(100,Posture + dt*(Parry.Held ? 34 : 16)*(.38f+.62f*Hp/MaxHp));
    }
    private void GuardInput()
    {
        if (Gunner || roll>0 || stun>0 || Broken>0) return;
        if (attack>0)
        {
            if (!right || victim!=null || hit || attack < .66f*attackLength) return;
            attack=0; queued=false; comboTime=0;
        }
        if (right)
        {
            ShowMove(Habit.Guard);Parry.Raise();
            if (guardClip==null)rig.Model.Play("Parry",0,1,true);
            if (!guardHeld) Parry.Release();
        }
        else if (guardHeld && !Parry.Held)
        {
            Parry.Raise(); Parry.Consume();
        }
    }
    private bool Defend(EnemyKnight enemy,float damage,bool ranged)
    {
        if (Gunner || !Parry.Active || Broken>0 || stun>0) return false;
        var direction=Flat(enemy.Position-Position).Normalized();
        if (Forward.Dot(direction)<-.1f && enemy.GodTime<=0 && !ranged) return false;
        bool perfect=Parry.Open;
        Parry.Consume(); quiet=1;
        var p=enemy.ClashPosition();
        ReactToContact(perfect,direction,damage,enemy.Incoming);
        recoilWeight=Clamp(damage/21,.35f,1.25f)*(perfect?.46f:1);
        recoilSide=guardClip!.EndsWith("Left")?-1:1;
        guardSlide=perfect?.13f:Min(1.9f,.066f*damage);
        game.Fx.Leak(p,direction,enemy.Kind,perfect,chainHeat);
        if (perfect)
        {
            Book.Learn(game,enemy);counterTime=.48f;swapWindow=.65f;juggle=false; game.Fx.Parry(p,direction); game.Sound.Play(Cue.Parry);
            Shake(.041f); game.Freeze(.05f);
        }
        else
        {
            game.Fx.Sparks(p,"e9f4ff",7); game.Sound.Play(Cue.Block);
            Shake(.022f);
            Hp=Max(0,Hp-damage*.15f);
            Posture=Max(0,Posture-Max(9,damage*1.4f));
            if (Posture==0)
            {
                BreakPosture(1.1f); quiet=1.1f;
                game.Sound.Play(Cue.Impact);
            }
        }
        enemy.Guarded(perfect,ranged);
        return true;
    }
}
