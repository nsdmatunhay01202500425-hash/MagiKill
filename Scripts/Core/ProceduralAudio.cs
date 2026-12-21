public enum Cue { Arc, Rupture, Block, Expose, Slip, Parry, Swing, Click, Shot, Fire, Thunder, Blink, Rubble, Crackle, Roll, Impact, Fizzle, CatchNotice }
public partial class ProceduralAudio : AudioStreamPlayer
{
    private const int Rate = 24000;
    private sealed class Voice(Cue id, float duration, float gain)
    {
        public Cue Id = id;
        public float Time, Low, Prev, Duration = duration, Gain = gain;
    }
    private readonly List<Voice> voices = [];
    private readonly Random random = new(847);
    private AudioStreamGeneratorPlayback? playback;
    public override void _Ready()
    {
        Stream = new AudioStreamGenerator { MixRate = Rate, BufferLength = .095f };
        SetProcess(false);
    }
    private double quiet;
    private void Release()
    {
        SetProcess(false);
        Stop();
        playback?.Dispose();
        playback = null;
    }
    public override void _ExitTree() => Shutdown();
    public void Shutdown()
    {
        voices.Clear();
        Release();
        Stream = null;
    }
    public void Play(Cue id, float gain = 1)
    {
        if (Stream == null || voices.Count >= 18) return;
        quiet = 0;
        if (playback == null)
        {
            base.Play();
            playback = (AudioStreamGeneratorPlayback)GetStreamPlayback();
            SetProcess(true);
        }
        voices.Add(new(id, id switch { Cue.Parry => .83f, Cue.Thunder => 1.14f, Cue.Fire => .72f, Cue.Click => .105f, Cue.Shot => .48f, Cue.Blink => .38f, Cue.Crackle => .26f, _ => .32f }, gain));
    }
    private float Sample(Voice v)
    {
        float t = v.Time, f = t / v.Duration, n = random.NextSingle() * 2 - 1;
        v.Time += 1f / Rate;
        v.Low += .065f * (n - v.Low);
        float grit = n - v.Prev; v.Prev = n;
        float sweep = Sin(Pi * f);
        float value = v.Id switch
        {
            Cue.CatchNotice => (n*.22f+Sin(Tau*t*(910+3700*t))*.63f+grit*.24f)*Exp(-29*t),
            Cue.Arc => (grit*.85f+n*.44f)*Exp(-13*t)*(.38f+Pow(Abs(Sin(92*t+Sin(57*t))),9)*2.6f),
            Cue.Rupture => (3.6f*v.Low+Sin((710-880*t)*t)+grit*.4f)*Exp(-11*t),
            Cue.Block => (1.4f*v.Low+grit*.44f+Sin(1920*t)+.45f*Sin(4564*t))*Exp(-28*t),
            Cue.Expose => (grit*Exp(-48*t)+Sin(16233*t)+Sin(24738*t)*.67f)*Exp(-13*t),
            Cue.Slip => sweep*(v.Low*2.2f+n*.14f)*Exp(-4*t),
            Cue.Parry => (Sin(Tau * 1782 * t) + .58f * Sin(Tau * 3049 * t) + .42f * Sin(Tau * 4213 * t) + grit * Exp(-90 * t)) * Exp(-6 * t),
            Cue.Click => (grit * .65f + Sin(Tau * 1130 * t)) * Exp(-115 * (t % .058f)),
            Cue.Shot => (n * 2 * Exp(-30 * t) + v.Low * 4 + Sin(Tau * (176 - 230 * t) * t) * Exp(-15 * t)) * Exp(-6 * t),
            Cue.Thunder => grit * Exp(-10 * t) * 1.6f + v.Low * 5 * Abs(Cos(17 * t)),
            Cue.Fire => v.Low * 5 + n * .23f + Sin(Tau * (92 - 60 * t) * t) * Exp(-7 * t),
            Cue.Fizzle => sweep * (n * .4f + v.Low) * Exp(-9 * t),
            Cue.Blink => sweep * (v.Low * 2 + .35f * Sin(Tau * t * (870 - 790 * f))),
            Cue.Swing => sweep * (v.Low * 3 + .32f * n),
            Cue.Crackle => n * .12f + (random.NextSingle() < .002f ? grit : 0),
            Cue.Roll => sweep * v.Low * 2,
            Cue.Rubble => v.Low * 3 + n * .45f * Pow(Abs(Sin(47 * t)), 6),
            _ => n * Exp(-27 * t) + Sin(Tau * 117 * t) * Exp(-15 * t)
        };
        return value * (1 - f) * v.Gain;
    }
    public override void _Process(double delta)
    {
        if (playback == null) return;
        // Let buffered samples drain, then avoid mixing silence between encounters.
        if (voices.Count == 0 && (quiet += delta) > .2)
        {
            Release();
            return;
        }
        int available = playback.GetFramesAvailable();
        for (int i = 0; i < available; i++)
        {
            float value = 0;
            for (int j = voices.Count - 1; j >= 0; j--)
            {
                var v = voices[j]; value += Sample(v);
                if (v.Time >= v.Duration) voices.RemoveAt(j);
            }
            float s = Tanh(value * .29f);
            playback.PushFrame(new(s, s));
        }
    }
}
