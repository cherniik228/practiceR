using System.IO;
using System.Media;
using System.Windows.Threading;

namespace практикаР
{
    /// <summary>
    /// Проигрывание фанфар: чем ближе к первому месту, тем больше и сильнее фанфары.
    /// </summary>
    public static class Fanfare
    {
        /// <summary>Запустить фанфары для занятого места (1 — самое сильное).</summary>
        public static void Play(int rank)
        {
            // Сила фанфар уменьшается с ростом места, но минимум — одна нота.
            int strength = Math.Max(1, 6 - rank);          // 5 нот для 1-го места ... 1 нота
            double durationFactor = Math.Max(0.25, 1.0 - (rank - 1) * 0.12); // длительность нот

            // Частоты восходящего мажорного трезвучия + верхние октавы (чем выше место — тем "богаче")
            int[] baseNotes = rank == 1
                ? new[] { 523, 659, 784, 1047, 1319, 1568 }   // богатая до-мажорная фанфара
                : new[] { 523, 659, 784, 1047 };

            var players = new List<SoundPlayer>();
            for (int i = 0; i < strength; i++)
            {
                double freq = baseNotes[i % baseNotes.Length] * (1.0 + (i / baseNotes.Length) * 0.25);
                int durMs = (int)(220 * durationFactor + i * 60);
                players.Add(CreateToneSound(freq, durMs, strength >= 4 ? 0.6 : 0.35));
            }

            PlaySequential(players, 0);
        }

        private static void PlaySequential(List<SoundPlayer> list, int index)
        {
            if (index >= list.Count) return;
            try { list[index].Play(); } catch { }
            var timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(260)
            };
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                PlaySequential(list, index + 1);
            };
            timer.Start();
        }

        /// <summary>Сгенерировать WAV-ноту (синус + обертона) в памяти.</summary>
        private static SoundPlayer CreateToneSound(double frequency, int durationMs, double volume)
        {
            const int sampleRate = 22050;
            int samples = sampleRate * durationMs / 1000;
            var ms = new MemoryStream();
            using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true))
            {
                int dataLength = samples * 2;
                // WAV header
                w.Write("RIFF"u8);
                w.Write(36 + dataLength);
                w.Write("WAVE"u8);
                w.Write("fmt "u8);
                w.Write(16);
                w.Write((short)1);           // PCM
                w.Write((short)1);           // mono
                w.Write(sampleRate);
                w.Write(sampleRate * 2);
                w.Write((short)2);
                w.Write((short)16);
                w.Write("data"u8);
                w.Write(dataLength);

                for (int i = 0; i < samples; i++)
                {
                    double t = (double)i / sampleRate;
                    double envelope = Math.Min(1.0, i / (sampleRate * 0.02))                 // атака
                                    * Math.Exp(-2.0 * i / samples);                          // затухание
                    double value = Math.Sin(2 * Math.PI * frequency * t) * envelope * volume
                                 + Math.Sin(2 * Math.PI * frequency * 2 * t) * envelope * volume * 0.3; // обертона
                    short s = (short)(Math.Clamp(value, -1, 1) * short.MaxValue);
                    w.Write(s);
                }
                w.Flush();
            }
            ms.Position = 0;
            var player = new SoundPlayer(ms);
            try { player.Load(); } catch { }
            return player;
        }
    }
}
