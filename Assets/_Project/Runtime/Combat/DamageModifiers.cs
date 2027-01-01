using System;
using System.Collections.Generic;

namespace SphereCorridor.Combat
{
    /// <summary>Per-entity modifiers. Scaled simulation time is supplied by the caller.</summary>
    public sealed class DamageModifiers
    {
        private struct Entry
        {
            public string Id;
            public float Flat;
            public float Percent;
            public float End;
        }

        private readonly List<Entry> entries = new List<Entry>();

        /// <summary>The same source refreshes. Different sources stack. Zero duration lasts until removed.</summary>
        public bool Set(string id, float flat, float percent, float seconds, float now)
        {
            if (string.IsNullOrWhiteSpace(id) || !Finite(flat) || !Finite(percent) ||
                seconds < 0f || !Finite(seconds) || !Finite(now + seconds))
            {
                return false;
            }

            Remove(id);
            entries.Add(new Entry
            {
                Id = id, Flat = flat, Percent = percent,
                End = seconds == 0f ? float.PositiveInfinity : now + seconds
            });
            return true;
        }

        public bool Remove(string id)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Id == id)
                {
                    entries.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        public void Clear() => entries.Clear();

        public void ClearTemporary()
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (!float.IsPositiveInfinity(entries[i].End))
                {
                    entries.RemoveAt(i);
                }
            }
        }

        public void Totals(float now, out float flat, out float percent)
        {
            flat = 0f;
            percent = 0f;
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                Entry entry = entries[i];
                if (entry.End <= now)
                {
                    entries.RemoveAt(i);
                    continue;
                }

                flat += entry.Flat;
                percent += entry.Percent;
            }
        }

        public static float Calculate(float amount, float flat, float percent)
        {
            float total = Math.Max(0f, amount + flat) * Math.Max(0f, 1f + percent / 100f);
            return Finite(total) ? total : 0f;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
