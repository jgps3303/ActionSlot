using UnityEngine;

/// <summary>
/// 開頭畫面的程式合成音效（專案目前沒有音效素材，先用合成的暫代；之後有正式素材直接換 AudioClip 即可）：
/// 爐火環境音、魯特琴撥弦循環（Karplus-Strong）、鏡頭推進的風聲、紙片翻起、棋盤落桌的悶響。
/// 每個 clip 只合成一次（第一次取用時）。
/// </summary>
public static class TitleAudio
{
    const int Rate = 22050;
    static AudioClip ambience, lute, whoosh, flap, thump, pop;

    public static AudioClip Ambience => ambience != null ? ambience : ambience = MakeAmbience();
    public static AudioClip Lute => lute != null ? lute : lute = MakeLute();
    public static AudioClip Whoosh => whoosh != null ? whoosh : whoosh = MakeWhoosh();
    public static AudioClip Flap => flap != null ? flap : flap = MakeFlap();
    public static AudioClip Thump => thump != null ? thump : thump = MakeThump();
    public static AudioClip Pop => pop != null ? pop : pop = MakePop();

    static AudioClip Clip(string name, float[] data)
    {
        var c = AudioClip.Create(name, data.Length, 1, Rate, false);
        c.SetData(data, 0);
        return c;
    }

    // 爐火：低頻隆隆（褐噪音）＋隨機的木柴爆裂聲；8 秒無縫循環（頭尾交叉淡化）
    static AudioClip MakeAmbience()
    {
        int n = Rate * 8, fade = Rate / 2;
        var d = new float[n + fade];
        var r = new System.Random(7);
        float brown = 0, lp = 0;
        for (int i = 0; i < d.Length; i++)
        {
            brown = Mathf.Clamp(brown + ((float)r.NextDouble() * 2 - 1) * 0.02f, -1f, 1f) * 0.998f;
            lp += (brown - lp) * 0.05f;
            d[i] = lp * 0.5f;
        }
        int pops = 70;
        for (int k = 0; k < pops; k++)
        {
            int at = r.Next(0, d.Length - Rate / 8);
            float amp = 0.05f + (float)r.NextDouble() * (r.NextDouble() < 0.15 ? 0.35f : 0.12f);
            int len = Rate / 60 + r.Next(0, Rate / 40);
            float hp = 0, prev = 0;
            for (int i = 0; i < len; i++)
            {
                float w = (float)r.NextDouble() * 2 - 1;
                hp = 0.7f * (hp + w - prev); prev = w;   // 高通：清脆的劈啪
                d[at + i] += hp * amp * Mathf.Exp(-i / (len * 0.25f));
            }
        }
        var o = new float[n];
        for (int i = 0; i < n; i++) o[i] = d[i];
        for (int i = 0; i < fade; i++) { float t = (float)i / fade; o[i] = o[i] * t + d[n + i] * (1 - t); }
        return Clip("TitleAmbience", o);
    }

    // 魯特琴：Am–F–C–G–Am–F–G–Am 分解和弦，84 BPM，8 小節循環
    static AudioClip MakeLute()
    {
        const float bpm = 84f;
        float beat = 60f / bpm, bar = beat * 4;
        int[][] chords = {
            new[] { 57, 64, 69, 72 }, new[] { 53, 60, 65, 69 }, new[] { 48, 55, 64, 67 }, new[] { 55, 62, 67, 71 },
            new[] { 57, 64, 69, 72 }, new[] { 53, 60, 65, 69 }, new[] { 55, 62, 67, 71 }, new[] { 57, 64, 69, 76 },
        };
        int n = Mathf.RoundToInt(bar * chords.Length * Rate);
        var d = new float[n];
        var r = new System.Random(3);
        int[] pattern = { 0, 1, 2, 3, 2, 1, 2, 3 };   // 每小節 8 個八分音符
        for (int b = 0; b < chords.Length; b++)
        {
            var c = chords[b];
            Pluck(d, b * bar, c[0] - 12, 0.32f, 2.6f, r);                         // 低音
            for (int k = 0; k < 8; k++)
            {
                float t = b * bar + k * beat * 0.5f + (float)(r.NextDouble() * 0.012);   // 一點人味的時間誤差
                Pluck(d, t, c[pattern[k]], k == 0 ? 0.22f : 0.15f + (float)r.NextDouble() * 0.04f, 1.6f, r);
            }
        }
        // 尾巴繞回開頭（循環時最後幾個音的餘韻不會被切掉）
        float peak = 0;
        foreach (var v in d) peak = Mathf.Max(peak, Mathf.Abs(v));
        if (peak > 0.9f) for (int i = 0; i < n; i++) d[i] *= 0.9f / peak;
        return Clip("TitleLute", d);
    }

    static void Pluck(float[] d, float time, int midi, float amp, float dur, System.Random r)
    {
        float f = 440f * Mathf.Pow(2f, (midi - 69) / 12f);
        int period = Mathf.Max(2, Mathf.RoundToInt(Rate / f));
        var buf = new float[period];
        float lp = 0;
        for (int i = 0; i < period; i++) { lp += (((float)r.NextDouble() * 2 - 1) - lp) * 0.6f; buf[i] = lp; }   // 稍微柔化的初始噪音＝指腹撥弦
        int start = Mathf.RoundToInt(time * Rate), len = Mathf.RoundToInt(dur * Rate);
        float decay = 0.996f - Mathf.Clamp01((f - 200f) / 2000f) * 0.004f;   // 高音衰減快一點
        int idx = 0;
        for (int i = 0; i < len; i++)
        {
            int at = (start + i) % d.Length;   // 超出結尾的餘韻繞回開頭
            int nx = (idx + 1) % period;
            float y = buf[idx];
            buf[idx] = (buf[idx] + buf[nx]) * 0.5f * decay;
            idx = nx;
            float env = i < 40 ? i / 40f : 1f;
            d[at] += y * amp * env;
        }
    }

    // 鏡頭推進：濾波噪音，聲音由低變亮再消失
    static AudioClip MakeWhoosh()
    {
        int n = Mathf.RoundToInt(Rate * 1.1f);
        var d = new float[n];
        var r = new System.Random(11);
        float lp = 0, lp2 = 0;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float cut = Mathf.Lerp(0.02f, 0.25f, Mathf.Sin(t * Mathf.PI));
            lp += (((float)r.NextDouble() * 2 - 1) - lp) * cut;
            lp2 += (lp - lp2) * cut;
            float env = Mathf.Pow(Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI), 1.6f);
            d[i] = lp2 * env * 1.6f;
        }
        return Clip("TitleWhoosh", d);
    }

    // 紙片翻起：很短的沙沙聲
    static AudioClip MakeFlap()
    {
        int n = Mathf.RoundToInt(Rate * 0.16f);
        var d = new float[n];
        var r = new System.Random(5);
        float lp = 0;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            lp += (((float)r.NextDouble() * 2 - 1) - lp) * 0.35f;
            float env = Mathf.Min(1f, t * 25f) * Mathf.Exp(-t * 9f) * (1f + 0.6f * Mathf.Sin(t * 90f));
            d[i] = lp * env * 0.7f;
        }
        return Clip("TitleFlap", d);
    }

    // 棋盤落在吧台上：低頻下滑的悶響＋木頭敲擊
    static AudioClip MakeThump()
    {
        int n = Mathf.RoundToInt(Rate * 0.6f);
        var d = new float[n];
        var r = new System.Random(9);
        float ph = 0, ph2 = 0, lp = 0;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / Rate;
            float f = Mathf.Lerp(42f, 85f, Mathf.Exp(-t * 18f));
            ph += 2 * Mathf.PI * f / Rate;
            ph2 += 2 * Mathf.PI * 210f / Rate;
            lp += (((float)r.NextDouble() * 2 - 1) - lp) * 0.08f;
            d[i] = Mathf.Sin(ph) * Mathf.Exp(-t * 9f) * 0.8f
                 + Mathf.Sin(ph2) * Mathf.Exp(-t * 40f) * 0.25f
                 + lp * Mathf.Exp(-t * 25f) * 0.9f;
        }
        return Clip("TitleThump", d);
    }

    // 立牌立起：輕巧的「啵」
    static AudioClip MakePop()
    {
        int n = Mathf.RoundToInt(Rate * 0.12f);
        var d = new float[n];
        float ph = 0;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / Rate;
            ph += 2 * Mathf.PI * Mathf.Lerp(900f, 380f, t / 0.12f) / Rate;
            d[i] = Mathf.Sin(ph) * Mathf.Exp(-t * 38f) * 0.35f;
        }
        return Clip("TitlePop", d);
    }
}
