// A rune stone's sound as the engine plays it (made off the main thread, once for each rune where it is heard:
// Model/RuneSounds.cs).
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Runestones.Model;

namespace Hearthwick.Runestones
{
    public static class RuneSound
    {
        static readonly Dictionary<(string, RuneRoom), Task<AudioStreamWav>> made = new();

        /// <summary>The sound of this rune waking, or null while it is still being made (asking starts it).</summary>
        public static AudioStreamWav Of(Rune r, RuneRoom room)
        {
            if (!made.TryGetValue((r.Id, room), out var t)) made[(r.Id, room)] = t = Task.Run(() => ToStream(RuneSounds.Render(r, room)));
            if (t.IsFaulted) return null;
            return t.IsCompleted ? t.Result : null;
        }

        static AudioStreamWav ToStream(float[] s)
        {
            var data = new byte[s.Length * 2];
            for (int i = 0; i < s.Length; i++)
            {
                short v = (short)Math.Clamp((int)MathF.Round(s[i] * 32767f), short.MinValue, short.MaxValue);
                data[2 * i] = (byte)(v & 0xff); data[2 * i + 1] = (byte)((v >> 8) & 0xff);
            }
            return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = RuneSounds.Rate, Stereo = false, Data = data };
        }
    }
}
