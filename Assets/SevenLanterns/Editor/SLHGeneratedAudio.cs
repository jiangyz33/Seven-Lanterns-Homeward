#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The world's sound effects, synthesised from oscillators and seeded noise when the generator runs. Nothing here is
/// recorded or sampled: every clip is an original, deterministic signal written to Art/Generated/Audio as a WAV and
/// imported as a plain PCM clip that plays on desktop and in VR alike.
/// </summary>
internal static class SLHGeneratedAudio
{
    internal const string Folder = SLHGeneratedArt.Root + "/Audio";
    private const int Rate = 22050;

    // The order SLHActorBuilder wires into SLHPlayer (the first eleven) and into each enemy view (the rest).
    // After the enemy's five come the staff's burst, the stele's key, its two answers, a part knocked off an enemy,
    // and a level won.
    internal static readonly string[] Names = { "Swing", "Hit", "Skill", "Block", "Hurt", "Down", "Pickup", "Collect", "Click", "Lamp", "Dash", "Rush", "Sweep", "Slam", "Blast", "Burn",
        "Burst", "Key", "Denied", "Given", "Shatter", "Level" };

    // Same random run on every generation, so the files do not churn under version control.
    private static uint seed = 0x5E71A11u;
    private static float Noise()
    {
        seed = seed * 1664525u + 1013904223u;
        return ((seed >> 8) & 0xFFFF) / 32768f - 1f;
    }

    // The synth runs one sample at a time. This is a one-pole low pass of which only the complement is kept: the
    // input minus what slipped through, so the noise above a cutoff that the caller sweeps.
    private class Band
    {
        private float low;
        public float Process(float input, float openness)
        {
            low += (input - low) * openness;
            return input - low - (low * .35f);
        }
    }

    private delegate float Voice(float t);

    private static float[] Render(float seconds, Voice voice)
    {
        int count = Mathf.CeilToInt(seconds * Rate);
        float[] samples = new float[count];
        float peak = 0f;
        for (int i = 0; i < count; i++)
        {
            float value = Mathf.Clamp(voice(i / (float)Rate), -1f, 1f);
            // Fades at both ends keep a clip from clicking when it starts or stops: a few milliseconds in, and out over
            // the last eighth or 20 ms, whichever is longer, so a note still ringing is not cut off.
            float edge = Mathf.Min(1f, i / 110f, (count - 1 - i) / Mathf.Max(441f, count * .125f));
            samples[i] = value * edge;
            peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
        }
        if (peak > 0f) for (int i = 0; i < count; i++) samples[i] *= .82f / peak;
        return samples;
    }

    // Air split by a blade: noise whose band sweeps upward and opens up, then is gone.
    private static float[] Swing()
    {
        Band band = new Band();
        return Render(.24f, t =>
        {
            float k = t / .24f;
            float envelope = Mathf.Min(1f, k / .18f) * (1f - k) * (1f - k) * 1.4f;
            return band.Process(Noise(), .04f + k * .3f) * envelope;
        });
    }

    // Steel meeting something: a burst of noise and six inharmonic partials that die at different rates.
    private static float[] Hit()
    {
        Band band = new Band();
        float[] ratios = { 1f, 1.41f, 2.03f, 2.78f, 3.92f, 5.21f }, decays = { 14f, 17f, 21f, 26f, 32f, 40f };
        return Render(.34f, t =>
        {
            float value = band.Process(Noise(), .5f) * Mathf.Exp(-t * 90f) * .9f;
            for (int p = 0; p < 6; p++) value += Mathf.Sin(2f * Mathf.PI * 392f * ratios[p] * t) * Mathf.Exp(-t * decays[p]) * (.5f / (p + 1));
            return value;
        });
    }

    // A skill let go: a tone climbing an octave and a half, with light sprinkled over it.
    private static float[] Skill()
    {
        Band band = new Band();
        return Render(.5f, t =>
        {
            float k = t / .5f;
            float envelope = Mathf.Sin(Mathf.Min(1f, k * 1.15f) * Mathf.PI);
            float sweep = Mathf.Sin(2f * Mathf.PI * (330f * t + (1320f - 330f) * t * t / (2f * .5f)));
            float sparkle = Mathf.Sin(2f * Mathf.PI * 2640f * t) * (.35f * Mathf.Max(0f, Mathf.Sin(t * 96f)));
            return (sweep * .7f + sparkle + band.Process(Noise(), .6f) * .18f) * envelope;
        });
    }

    // A blow caught: a wooden thud under a short ring of metal.
    private static float[] Block()
    {
        Band band = new Band();
        return Render(.22f, t =>
        {
            float thud = Mathf.Sin(2f * Mathf.PI * 112f * t) * Mathf.Exp(-t * 26f);
            float knock = band.Process(Noise(), .12f) * Mathf.Exp(-t * 70f) * 1.2f;
            float ring = (Mathf.Sin(2f * Mathf.PI * 880f * t) + .6f * Mathf.Sin(2f * Mathf.PI * 1247f * t)) * Mathf.Exp(-t * 30f) * .28f;
            return thud * .9f + knock + ring;
        });
    }

    // A wound: a dull knock and a tone that sinks.
    private static float[] Hurt()
    {
        Band band = new Band();
        return Render(.26f, t =>
        {
            float knock = band.Process(Noise(), .08f) * Mathf.Exp(-t * 48f) * 1.3f;
            float sinking = Mathf.Sin(2f * Mathf.PI * (222f * t - 260f * t * t / (2f * .26f))) * Mathf.Exp(-t * 11f);
            return knock * .8f + sinking * .8f;
        });
    }

    // Going down: a long tone that falls two octaves and fades.
    private static float[] Down()
    {
        return Render(.85f, t =>
        {
            float k = t / .85f;
            float falling = Mathf.Sin(2f * Mathf.PI * (330f * t - (330f - 82f) * t * t / (2f * .85f)));
            float tremolo = .7f + .3f * Mathf.Sin(2f * Mathf.PI * 7f * t);
            float thud = Mathf.Sin(2f * Mathf.PI * 70f * t) * Mathf.Exp(-t * 9f);
            return (falling * .7f * tremolo + thud * .8f) * (1f - k * k);
        });
    }

    // Two plucked notes a fifth apart: something taken up. The second rings out before the clip ends.
    private static float[] Pickup()
    {
        return Render(.3f, t =>
        {
            float first = Mathf.Sin(2f * Mathf.PI * 659f * t) * Mathf.Exp(-t * 16f);
            float later = t > .07f ? Mathf.Sin(2f * Mathf.PI * 988f * (t - .07f)) * Mathf.Exp(-(t - .07f) * 13f) : 0f;
            return first * .6f + later * .8f;
        });
    }

    // A coin: two high notes in quick succession.
    private static float[] Collect()
    {
        return Render(.32f, t =>
        {
            float first = Mathf.Sin(2f * Mathf.PI * 1976f * t) * Mathf.Exp(-t * 20f);
            float later = t > .06f ? Mathf.Sin(2f * Mathf.PI * 2637f * (t - .06f)) * Mathf.Exp(-(t - .06f) * 15f) : 0f;
            return first * .5f + later * .7f;
        });
    }

    // A button's tick.
    private static float[] Click()
    {
        Band band = new Band();
        return Render(.05f, t => Mathf.Sin(2f * Mathf.PI * 1760f * t) * Mathf.Exp(-t * 120f) * .8f + band.Process(Noise(), .9f) * Mathf.Exp(-t * 400f) * .5f);
    }

    // A lamp relit: a major chord rung out slowly, with a shimmer on top.
    private static float[] Lamp()
    {
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f };
        return Render(1.3f, t =>
        {
            float value = 0f;
            for (int n = 0; n < notes.Length; n++) value += Mathf.Sin(2f * Mathf.PI * notes[n] * t) * Mathf.Exp(-t * (2.4f + n * .7f)) / (n + 1.5f);
            value += Mathf.Sin(2f * Mathf.PI * 3951f * t) * Mathf.Exp(-t * 5f) * .1f * Mathf.Max(0f, Mathf.Sin(t * 40f));
            return value;
        });
    }

    // A dash: the foot pushing off, then air rushing past and thinning out behind.
    private static float[] Dash()
    {
        Band band = new Band();
        return Render(.3f, t =>
        {
            float k = t / .3f;
            float push = Mathf.Sin(2f * Mathf.PI * 96f * t) * Mathf.Exp(-t * 34f) * 1.1f;
            float rush = band.Process(Noise(), .07f + k * .36f) * Mathf.Min(1f, k / .12f) * (1f - k) * (1f - k) * 1.7f;
            return push + rush;
        });
    }

    // A guard's charge: a growl that swells, air torn behind something heavy, and the ground shaking under it.
    private static float[] Rush()
    {
        Band band = new Band();
        return Render(.55f, t =>
        {
            float k = t / .55f;
            float growl = Mathf.Sin(2f * Mathf.PI * (74f + 40f * k) * t + 2.4f * Mathf.Sin(2f * Mathf.PI * 31f * t)) * k * k;
            float tear = band.Process(Noise(), .06f + k * .5f) * Mathf.Min(1f, k / .3f) * (1f - k * k) * 1.6f;
            float ground = Mathf.Sin(2f * Mathf.PI * 46f * t) * k * .5f;
            return growl * .9f + tear + ground;
        });
    }

    // A sweep: one broad stroke of air passing from one side to the other, edged with steel.
    private static float[] Sweep()
    {
        Band band = new Band();
        return Render(.4f, t =>
        {
            float k = t / .4f;
            float stroke = band.Process(Noise(), .05f + k * .22f) * Mathf.Sin(k * Mathf.PI) * 1.8f;
            float edge = Mathf.Sin(2f * Mathf.PI * (1760f - 700f * k) * t) * Mathf.Exp(-t * 7f) * .16f;
            return stroke + edge;
        });
    }

    // Something heavy meeting the ground: a deep blow, a crack of grit, and the thinnest ring of shattered stone.
    private static float[] Slam()
    {
        Band band = new Band();
        return Render(.5f, t =>
        {
            float blow = Mathf.Sin(2f * Mathf.PI * (88f * t - 40f * t * t)) * Mathf.Exp(-t * 9f) * 1.2f;
            float grit = band.Process(Noise(), .16f) * Mathf.Exp(-t * 26f) * 1.1f;
            float stone = Mathf.Sin(2f * Mathf.PI * 2093f * t) * Mathf.Exp(-t * 24f) * .12f;
            return blow + grit + stone;
        });
    }

    // A burst at a distance: a sharp crack of air over a long low boom, then debris pattering away.
    private static float[] Blast()
    {
        Band band = new Band(), gritBand = new Band();
        return Render(.7f, t =>
        {
            float crack = band.Process(Noise(), .8f) * Mathf.Exp(-t * 60f) * 1.3f;
            float boom = Mathf.Sin(2f * Mathf.PI * (62f * t + 30f * t * t)) * Mathf.Exp(-t * 6f) * 1.1f;
            float debris = gritBand.Process(Noise(), .05f) * Mathf.Exp(-t * 5f) * (t > .05f ? .7f : 0f) * Mathf.Max(0f, Mathf.Sin(t * 73f));
            return crack + boom + debris;
        });
    }

    // Ground burning: a low roar with crackles scattered through it, steady enough to loop under a burning patch.
    private static float[] Burn()
    {
        Band roar = new Band(), crackle = new Band();
        return Render(1.1f, t =>
        {
            float k = t / 1.1f;
            float envelope = Mathf.Min(1f, k / .15f) * Mathf.Min(1f, (1f - k) / .25f);
            float snap = crackle.Process(Noise(), .9f) * Mathf.Max(0f, Mathf.Sin(t * 57f) * Mathf.Sin(t * 23f) - .55f) * 2.4f;
            return (roar.Process(Noise(), .035f) * 1.5f + snap) * envelope;
        });
    }

    /// <summary>Writes every clip to the generated audio folder and returns them in the order of <see cref="Names"/>.</summary>
    // The staff's burst: a crack, a boom that falls as it goes, and a long tumble of debris after it.
    private static float[] Burst()
    {
        Band band = new Band(), rubble = new Band();
        return Render(2.2f, t =>
        {
            float crack = band.Process(Noise(), .9f) * Mathf.Exp(-t * 40f) * 1.4f;
            float boom = Mathf.Sin(2f * Mathf.PI * (48f * t + 14f * t * t)) * Mathf.Exp(-t * 2.4f) * 1.2f;
            float fall = rubble.Process(Noise(), .03f) * Mathf.Exp(-t * 1.6f) * (t > .08f ? .9f : 0f) * Mathf.Max(0f, Mathf.Sin(t * 31f));
            return crack + boom + fall;
        });
    }

    // A key of the stele: stone tapped, short and low.
    private static float[] Key()
    {
        Band band = new Band();
        return Render(.07f, t => Mathf.Sin(2f * Mathf.PI * 740f * t) * Mathf.Exp(-t * 90f) * .8f + band.Process(Noise(), .7f) * Mathf.Exp(-t * 300f) * .5f);
    }

    // The stele keeps silent: a dull knock from inside the stone.
    private static float[] Denied()
    {
        Band band = new Band();
        return Render(.28f, t => Mathf.Sin(2f * Mathf.PI * (120f * t - 20f * t * t)) * Mathf.Exp(-t * 16f) * .9f + band.Process(Noise(), .12f) * Mathf.Exp(-t * 40f) * .5f);
    }

    // The stele gives: three notes rising out of a low warm tone, and a shimmer on top.
    private static float[] Given()
    {
        return Render(1.3f, t =>
        {
            float warm = Mathf.Sin(2f * Mathf.PI * 110f * t) * Mathf.Exp(-t * 2.2f) * .7f;
            float a = t > .05f ? Mathf.Sin(2f * Mathf.PI * 523.25f * (t - .05f)) * Mathf.Exp(-(t - .05f) * 6f) : 0f;
            float b = t > .25f ? Mathf.Sin(2f * Mathf.PI * 659.25f * (t - .25f)) * Mathf.Exp(-(t - .25f) * 6f) : 0f;
            float c = t > .45f ? Mathf.Sin(2f * Mathf.PI * 783.99f * (t - .45f)) * Mathf.Exp(-(t - .45f) * 5f) : 0f;
            float shimmer = t > .45f ? Mathf.Sin(2f * Mathf.PI * 2093f * (t - .45f)) * Mathf.Exp(-(t - .45f) * 4f) * .25f : 0f;
            return warm + (a + b + c) * .5f + shimmer;
        });
    }

    // A part knocked off an enemy: a crack, bright shards ringing as they scatter, and grit coming down.
    private static float[] Shatter()
    {
        Band band = new Band(), grit = new Band();
        return Render(.9f, t =>
        {
            float crack = band.Process(Noise(), .85f) * Mathf.Exp(-t * 70f) * 1.3f;
            float ring = Mathf.Sin(2f * Mathf.PI * (1318f * t + 2600f * (t % .09f))) * Mathf.Exp(-t * 7f) * (t > .01f ? .35f : 0f);
            float down = grit.Process(Noise(), .06f) * Mathf.Exp(-t * 4f) * (t > .06f ? .7f : 0f) * Mathf.Max(0f, Mathf.Sin(t * 89f));
            return crack + ring + down;
        });
    }

    // A level won: four bells rising, C, E, G and the C above, a fifth apart at the last, each rung a moment after the
    // one before it and left ringing.
    private static float[] Level()
    {
        return Render(1.2f, t =>
        {
            float all = 0f;
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int n = 0; n < notes.Length; n++)
            {
                float since = t - n * .13f;
                if (since < 0f) continue;
                float k = Mathf.Clamp01(since / .9f);
                float bell = Mathf.Sin(since * 6.2832f * notes[n]) + .4f * Mathf.Sin(since * 6.2832f * notes[n] * 2.01f) + .2f * Mathf.Sin(since * 6.2832f * notes[n] * 3.02f);
                all += bell * Mathf.Min(1f, since / .012f) * (1f - k) * (1f - k);
            }
            return all;
        });
    }

    internal static AudioClip[] Build()
    {
        SLHGeneratedArt.Folder(Folder);
        seed = 0x5E71A11u;
        // Each voice draws its own run of noise: rendered in this order, every clip is the same on every generation.
        float[][] signals = { Swing(), Hit(), Skill(), Block(), Hurt(), Down(), Pickup(), Collect(), Click(), Lamp(), Dash(), Rush(), Sweep(), Slam(), Blast(), Burn(), Burst(), Key(), Denied(), Given(), Shatter(), Level() };
        AudioClip[] clips = new AudioClip[Names.Length];
        for (int i = 0; i < Names.Length; i++)
        {
            string path = Folder + "/" + Names[i] + ".wav";
            byte[] file = WaveFile(signals[i]);
            // Only rewrite a clip whose signal changed, so a generation does not re-import unchanged sound.
            if (!File.Exists(path) || !SameBytes(File.ReadAllBytes(path), file)) File.WriteAllBytes(path, file);
        }
        AssetDatabase.Refresh();
        for (int i = 0; i < Names.Length; i++)
        {
            string path = Folder + "/" + Names[i] + ".wav";
            AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) throw new InvalidOperationException("Unity did not import the generated sound at " + path + ".");
            // Short effects: uncompressed, fully decoded and resident, single channel, so the first play is never late.
            // Import settings are kept per platform; the default serves the editor, an override would serve the build.
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad; settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.preloadAudioData = true;
            bool overridden = importer.ContainsSampleSettingsOverride(BuildTargetGroup.Standalone);
            if (!importer.forceToMono || importer.loadInBackground || !SameSettings(settings, importer.defaultSampleSettings)
                || (overridden && !SameSettings(settings, importer.GetOverrideSampleSettings(BuildTargetGroup.Standalone))))
            {
                importer.forceToMono = true; importer.loadInBackground = false;
                importer.defaultSampleSettings = settings;
                if (overridden) importer.SetOverrideSampleSettings(BuildTargetGroup.Standalone, settings);
                importer.SaveAndReimport();
            }
            clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clips[i] == null) throw new InvalidOperationException("The generated sound at " + path + " did not become an audio clip.");
        }
        return clips;
    }

    private static bool SameSettings(AudioImporterSampleSettings a, AudioImporterSampleSettings b)
    {
        return a.loadType == b.loadType && a.compressionFormat == b.compressionFormat && a.preloadAudioData == b.preloadAudioData;
    }

    private static bool SameBytes(byte[] a, byte[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }

    // A plain 16-bit mono PCM WAV: the one format every build target decodes without a codec.
    private static byte[] WaveFile(float[] samples)
    {
        byte[] data = new byte[44 + samples.Length * 2];
        using (BinaryWriter writer = new BinaryWriter(new MemoryStream(data)))
        {
            writer.Write(Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + samples.Length * 2); writer.Write(Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(Encoding.ASCII.GetBytes("fmt ")); writer.Write(16); writer.Write((ushort)1); writer.Write((ushort)1);
            writer.Write(Rate); writer.Write(Rate * 2); writer.Write((ushort)2); writer.Write((ushort)16);
            writer.Write(Encoding.ASCII.GetBytes("data")); writer.Write(samples.Length * 2);
            for (int i = 0; i < samples.Length; i++) writer.Write((ushort)(short)Math.Round(Mathf.Clamp(samples[i], -1f, 1f) * 32767f));
        }
        return data;
    }
}
#endif
