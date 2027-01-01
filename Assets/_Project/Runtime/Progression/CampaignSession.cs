using System;
using System.IO;
using System.Collections.Generic;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Generation;
using UnityEngine;

namespace SphereCorridor.Progression
{
    /// <summary>A checkpoint always means the start of the first uncleared stage.</summary>
    public sealed class CampaignSession
    {
        private const int Version = 2;
        private readonly CorridorRunDefinition run;
        private readonly CampaignSave save;
        private string savedText;
        private GeneratedRoute pinned;
        public CampaignPlan Plan { get; private set; }
        public bool CarryLives { get; }
        public int EntryLives { get; private set; }
        public IReadOnlyList<BonusBalance> EntryBonuses { get; private set; } = Array.Empty<BonusBalance>();
        public int Cleared { get; private set; }
        public bool Completed => !Plan.Continuous && Cleared == Plan.Stages.Count;
        public int Index => Completed ? Cleared : Cleared + 1;
        public bool Continuous => Plan.Continuous;
        public string Position => Continuous ? Index.ToString() : $"{Index}/{Plan.Stages.Count}";

        [Serializable]
        private sealed class Checkpoint
        {
            public BonusBalance[] bonuses;
            public int format, cleared, lives;
            public bool continuous, carry;
            public string manifest, revision, checksum;

            internal string Checksum() => LevelFingerprint.Hash(w =>
            {
                w.Write(format); w.Write(cleared); w.Write(lives); w.Write(continuous);
                w.Write(carry); w.Write(manifest); w.Write(revision);
                w.Write(bonuses.Length);
                foreach (var balance in bonuses)
                {
                    w.Write(balance.id ?? ""); w.Write(balance.remaining);
                }
            });
        }

        private CampaignSession(CorridorRunDefinition run, CampaignSave slot, CampaignPlan plan)
        {
            this.run = run;
            save = slot;
            Plan = plan;
            CarryLives = run.Campaign.CarryLives(plan.Tier);
            EntryLives = run.StartingLives;
        }

        public static CampaignSession Start(CorridorRunDefinition run, CampaignSave slot,
            int length, int tier, string mood, int seed, bool replace = false)
        {
            var plan = slot.Continuous ? CampaignPlan.AtIndex(run, 1, tier, mood, seed) :
                CampaignPlan.Create(run, length, tier, mood, seed);
            var session = new CampaignSession(run, slot, plan);
            // Validate the first playable graph before replacing any existing progress.
            session.Open();
            session.Persist(0, session.EntryLives, replace);
            return session;
        }

        public static CampaignSession Read(CorridorRunDefinition run, CampaignSave slot, bool backup = false)
        {
            string text = slot.Read(backup);
            Checkpoint data;
            try { data = JsonUtility.FromJson<Checkpoint>(text); }
            catch (ArgumentException ex) { throw new InvalidDataException("Salvataggio illeggibile.", ex); }
            if (data == null || data.format != Version || data.continuous != slot.Continuous ||
                data.cleared < 0 || data.cleared == int.MaxValue || data.lives < 1 ||
                string.IsNullOrEmpty(data.manifest) || string.IsNullOrEmpty(data.revision) ||
                data.bonuses == null || data.checksum != data.Checksum())
                throw new InvalidDataException("Salvataggio incompleto o modificato.");
            var plan = CampaignPlan.Load(run, data.manifest);
            var session = new CampaignSession(run, slot, plan);
            if (plan.Continuous != slot.Continuous || session.CarryLives != data.carry ||
                (!plan.Continuous && data.cleared > plan.Stages.Count) ||
                (plan.Continuous && plan.Stages[0].Index != Math.Max(1, data.cleared)))
                throw new InvalidDataException("Il piano o le regole delle vite sono incompatibili.");
            session.Cleared = data.cleared;
            session.EntryLives = data.lives;
            var restored = new BonusInventory(run.LevelProfile.Hazards.Bonuses, data.bonuses);
            session.EntryBonuses = Array.AsReadOnly(restored.ForNextLevel());
            session.savedText = text;
            if (backup)
            {
                if (!session.Completed) session.Open();
                slot.Write(text, null, true, true);
            }
            return session;
        }

        public GeneratedRoute Open()
        {
            if (Completed) throw new InvalidOperationException("Campagna già conclusa.");
            if (pinned != null) return pinned;
            // Keep the last cleared manifest on disk even when the next level cannot be built.
            if (Continuous && Plan.Stages[0].Index != Index)
            {
                var next = CampaignPlan.AtIndex(run, Index, Plan.Tier, Plan.Mood, Plan.Seed);
                if (next.RulesHash != Plan.RulesHash) throw new InvalidOperationException("Regole della serie cambiate.");
                Plan = next;
            }
            pinned = Plan.Open(Index);
            return pinned;
        }

        public bool Owns(CampaignStage stage) => !Completed && pinned != null &&
            stage != null && stage == pinned.Level.Plan.Stage && stage.Index == Index;

        public bool TryWin(CampaignStage stage, int remaining, BonusInventory inventory = null)
        {
            if (!Owns(stage) || remaining < 1) return false;
            if (run.Campaign.CarryLives(Plan.Tier) != CarryLives)
                throw new InvalidOperationException("Regola delle vite cambiata durante la partita.");
            int nextLives = CarryLives ? remaining : run.StartingLives;
            if (inventory != null && inventory.Catalog != run.LevelProfile.Hazards.Bonuses)
                throw new InvalidOperationException("Tabella bonus estranea alla partita.");
            bool final = !Continuous && Index == Plan.Stages.Count;
            Persist(Index, nextLives, false, final ? null : inventory?.ForNextLevel());
            return true;
        }

        private void Persist(int cleared, int lives, bool replace, BonusBalance[] bonuses = null)
        {
            var data = new Checkpoint
            {
                bonuses = bonuses ?? Array.Empty<BonusBalance>(),
                format = Version, cleared = cleared, lives = lives,
                continuous = Continuous, carry = CarryLives, manifest = Plan.ToJson(),
                revision = Guid.NewGuid().ToString("N")
            };
            data.checksum = data.Checksum();
            string text = JsonUtility.ToJson(data);
            save.Write(text, savedText, replace);
            // Publish the change only after the durable write. A failed win remains retryable.
            savedText = text;
            Cleared = cleared;
            EntryLives = lives;
            EntryBonuses = Array.AsReadOnly(data.bonuses);
            if (cleared > 0) pinned = null;
        }

        internal static bool Recoverable(Exception ex) =>
            ex is ArgumentException || ex is InvalidOperationException || ex is IOException ||
            ex is InvalidDataException || ex is UnauthorizedAccessException || ex is NotSupportedException ||
            ex is OverflowException || ex is System.Security.SecurityException;
    }
}
