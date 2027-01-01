// Listens to a whole song and works out its BPM and where the first beat is. It knows nothing about the game.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Arrowythm
{
    public class BeatFinder
    {
        public const int HZ = 200;                       // slices a second
        const double STEP = 1.0 / HZ;
        readonly int hz, channels;
        readonly double low, mid;                        // how fast the two filters follow
        double a, b, a2, b2;
        long heard;
        readonly double[] sum = new double[3];
        int slice, inSlice;
        readonly List<double>[] bands = { new List<double>(), new List<double>(), new List<double>() };
        /// <summary>How loud each slice is, for a picture of the song.</summary>
        public readonly List<float> loud = new List<float>();

        public BeatFinder(int hz, int channels)
        {
            this.hz = Math.Max(1, hz); this.channels = Math.Max(1, channels);
            low = 1 - Math.Exp(-2 * Math.PI * 160 / this.hz); mid = 1 - Math.Exp(-2 * Math.PI * 2500 / this.hz);
        }

        /// <summary>The next piece of the song: frames of samples, one for each channel in turn.</summary>
        public void Add(float[] data, int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                double x = 0;
                for (int c = 0; c < channels; c++) x += data[i * channels + c];
                x /= channels;
                if (double.IsNaN(x) || double.IsInfinity(x)) x = 0;
                a += (x - a) * low; a2 += (a - a2) * low; b += (x - b) * mid; b2 += (b - b2) * mid;
                double m = b2 - a2, h = x - b2;
                sum[0] += a2 * a2; sum[1] += m * m; sum[2] += h * h;
                inSlice++;
                if ((int)(++heard * HZ / hz) == slice) continue;
                slice++;
                double all = 0;
                for (int k = 0; k < 3; k++) { double e = sum[k] / inSlice; bands[k].Add(e); all += e; sum[k] = 0; }
                loud.Add((float)Math.Sqrt(all));
                inSlice = 0;
            }
        }

        public double Seconds => slice * STEP;

        /// <summary>bpm 0: there is no steady beat to find. sure: 0 to 1.</summary>
        public (double bpm, double offset, double sure) Find()
        {
            int n = slice;
            if (n < HZ * 5) return (0, 0, 0);
            var on = Hits(n);
            // how well the song fits itself when it is moved by a beat, for every length of beat
            int least = (int)(HZ * 60 / 210.0), most = (int)(HZ * 60 / 58.0);
            var like = new double[most * 4 + 8];
            var soft = new double[n];
            for (int i = 1; i < n - 1; i++) soft[i] = on[i - 1] * 0.5 + on[i] + on[i + 1] * 0.5;
            for (int lag = least - 2; lag < like.Length; lag++) { double q = 0; for (int i = lag; i < n; i++) q += soft[i] * soft[i - lag]; like[lag] = q / Math.Max(1, n - lag); }
            double usual = like.Skip(least).Average();
            double Near(double lag) { int i = (int)Math.Round(lag); return Math.Max(like[i], Math.Max(like[i - 1], like[i + 1])) - usual; }
            var tries = new List<(double lag, double score)>();
            for (int lag = least; lag <= most; lag++)
            {
                double bpm = 60.0 * HZ / lag, taste = Math.Log(bpm / 128, 2);
                tries.Add((lag, (Near(lag) + 0.6 * Near(lag * 2) + 0.4 * Near(lag * 4)) * Math.Exp(-0.5 * taste * taste / 0.45)));
            }
            var tops = tries.Where((q, i) => q.score > 0 && (i == 0 || tries[i - 1].score <= q.score) && (i == tries.Count - 1 || tries[i + 1].score < q.score)).OrderByDescending(q => q.score).Take(6).ToList();
            if (tops.Count == 0) return (0, 0, 0);
            // then every hit in the song is laid over one beat: at the right BPM they all land in the same place
            var times = new List<double>(); var weights = new List<double>();
            for (int i = 1; i < n - 1; i++)
            {
                if (on[i] <= 0 || on[i] < on[i - 1] || on[i] <= on[i + 1]) continue;
                double bend = on[i - 1] - 2 * on[i] + on[i + 1];
                times.Add((i + (bend < 0 ? 0.5 * (on[i - 1] - on[i + 1]) / bend : 0)) * STEP); weights.Add(on[i]);
            }
            double total = weights.Sum(), length = n * STEP;
            if (total <= 0) return (0, 0, 0);
            const int BINS = 96;
            var bin = new double[BINS];
            (double score, double phase) Fold(double bpm, double window)
            {
                double beat = 60 / bpm;
                Array.Clear(bin, 0, BINS);
                for (int i = 0; i < times.Count; i++) { double u = times[i] / beat; int k = (int)((u - Math.Floor(u)) * BINS); bin[k >= BINS ? 0 : k] += weights[i]; }
                int r = Math.Max(1, (int)Math.Round(window / beat * BINS));
                double run = 0, best = -1; int at = 0;
                for (int k = -r; k <= r; k++) run += bin[(k + BINS) % BINS];
                for (int k = 0; k < BINS; k++) { if (run > best) { best = run; at = k; } run += bin[(k + r + 1) % BINS] - bin[(k - r + BINS) % BINS]; }
                double mean = 0, w = 0;
                for (int k = -r; k <= r; k++) { double v = bin[(at + k + BINS) % BINS]; mean += v * k; w += v; }
                return (best / total - (2 * r + 1) / (double)BINS, (at + 0.5 + (w > 0 ? mean / w : 0)) / BINS * beat);
            }
            double topBpm = 0, topScore = -1, topRaw = 0;
            foreach (var q in tops)
            {
                double at = 60.0 * HZ / q.lag, reach = at * 0.02, best = -1, bpm = at;
                foreach (double part in new[] { 0.2, 0.04, 0.008 })      // finer and finer: this much of a beat may be lost over the whole song
                {
                    double step = part * at / (length * at / 60), mid = bpm;
                    best = -1;
                    for (double v = mid - reach; v <= mid + reach; v += step) { double s = Fold(v, 0.02).score; if (s > best) { best = s; bpm = v; } }
                    reach = step * 2;
                }
                double score = best * (0.6 + 0.4 * q.score / tops[0].score);
                if (score > topScore) { topScore = score; topBpm = bpm; topRaw = best; }
            }
            // songs are nearly always made at a whole or a half BPM
            foreach (double whole in new[] { Math.Round(topBpm), Math.Round(topBpm * 2) / 2, Math.Round(topBpm * 10) / 10 })
                if (Math.Abs(whole - topBpm) * length / 60 < 0.15 && Fold(whole, 0.02).score > topRaw * 0.93) { topBpm = whole; break; }
            var end = Fold(topBpm, 0.012);
            double beatLength = 60 / topBpm, offset = end.phase;
            offset -= Math.Floor(offset / beatLength) * beatLength;
            return (topBpm, offset, Math.Max(0, Math.Min(1, topRaw / 0.5)));
        }

        /// <summary>Where something new starts to sound, and how clearly.</summary>
        double[] Hits(int n)
        {
            var on = new double[n];
            for (int k = 0; k < 3; k++)
            {
                var e = bands[k];
                double mean = e.Average();
                if (mean <= 0) continue;
                double weight = k == 0 ? 1.6 : 1, was = 0, was2 = 0;
                for (int i = 0; i < n; i++)
                {
                    double v = Math.Log(1 + 20 * e[i] / mean);
                    on[i] += weight * Math.Max(0, v - Math.Max(was, was2));
                    was2 = was; was = v;
                }
            }
            // only what stands out from the second around it
            var flat = new double[n];
            int half = HZ / 2;
            double run = 0;
            for (int i = 0; i < Math.Min(n, half); i++) run += on[i];
            for (int i = 0; i < n; i++)
            {
                if (i + half < n) run += on[i + half];
                if (i - half - 1 >= 0) run -= on[i - half - 1];
                int count = Math.Min(n - 1, i + half) - Math.Max(0, i - half) + 1;
                flat[i] = Math.Max(0, on[i] - 1.5 * run / count);
            }
            double cap = flat.Max() * 0.5;
            for (int i = 0; i < n; i++) flat[i] = Math.Min(cap, flat[i]);
            return flat;
        }
    }
}
