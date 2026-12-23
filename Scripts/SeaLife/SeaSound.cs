// The sea's sounds as the engine plays them (made once, off the main thread: Model/SeaSounds.cs).
using System;
using System.Threading.Tasks;
using Godot;
using Hearthwick.SeaLife.Model;

namespace Hearthwick.SeaLife
{
    public static class SeaSound
    {
        static Task<AudioStreamWav> bell, whale;

        public static AudioStreamWav Bell => Get(ref bell, SeaSounds.RenderBell);
        public static AudioStreamWav Whale => Get(ref whale, SeaSounds.RenderWhale);

        /// <summary>The sound (at SeaSounds.Rate), or null while it is still being made.</summary>
        public static AudioStreamWav Get(ref Task<AudioStreamWav> t, Func<float[]> render)
        {
            t ??= Task.Run(() => ToStream(render()));
            if (t.IsFaulted) return null;
            return t.IsCompleted ? t.Result : null;
        }

        /// <summary>The same sound, going round and round.</summary>
        public static AudioStreamWav Looped(AudioStreamWav wav)
        {
            wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward; wav.LoopBegin = 0; wav.LoopEnd = wav.Data.Length / 2;
            return wav;
        }

        static AudioStreamWav ToStream(float[] s)
        {
            var data = new byte[s.Length * 2];
            for (int i = 0; i < s.Length; i++)
            {
                short v = (short)Math.Clamp((int)MathF.Round(s[i] * 32767f), short.MinValue, short.MaxValue);
                data[2 * i] = (byte)(v & 0xff); data[2 * i + 1] = (byte)((v >> 8) & 0xff);
            }
            return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = SeaSounds.Rate, Stereo = false, Data = data };
        }
    }
}
