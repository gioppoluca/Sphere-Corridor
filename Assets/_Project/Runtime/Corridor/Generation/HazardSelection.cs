using System;

namespace SphereCorridor.Corridor.Generation
{
    public enum HazardExclusion { None, Level, Tier, Weight, Cost, Quota, Cooldown, Space, Dependency }

    public readonly struct HazardDraw
    {
        public HazardRule Rule { get; }
        public string RequiredBy { get; }
        public bool IsRequired => RequiredBy != null;
        public int Ticket { get; }
        public int TotalWeight { get; }
        public int Weight { get; }

        internal HazardDraw(HazardRule rule, int ticket, int total, int weight, string requiredBy = null)
        {
            Rule = rule;
            RequiredBy = requiredBy;
            Ticket = ticket;
            TotalWeight = total;
            Weight = weight;
        }
    }

    /// <summary>One cursor per run. A position filter can reject types, never multiply their odds.</summary>
    public sealed class HazardSelection
    {
        private readonly LevelBudgetPlan plan;
        private readonly int[] lastUsed;
        private readonly int[] occurrences;
        private readonly int[] weights;
        private GenerationRandom random;
        private bool placedOptional;

        public int Index { get; private set; } = -1;
        public int Remaining { get; private set; }
        public int TotalWeight { get; private set; }
        public int Overrun { get; private set; }
        internal bool Present(int i) => occurrences[i] > 0;

        internal HazardSelection(LevelBudgetPlan plan)
        {
            this.plan = plan;
            int count = plan.Rules.Count;
            lastUsed = new int[count];
            occurrences = new int[count];
            weights = new int[count];
        }

        public bool NextSegment()
        {
            if (Index + 1 >= plan.Budgets.Count) return false;
            Index++;
            Overrun = 0;
            placedOptional = false;
            Array.Clear(occurrences, 0, occurrences.Length);
            Remaining = plan.Budgets[Index];
            TotalWeight = 0;
            random = plan.TypeStream(Index);
            return true;
        }

        public HazardExclusion Evaluate(int index, out int weight, Predicate<HazardRule> canPlace = null)
        {
            if (Index < 0) throw new InvalidOperationException("Call NextSegment before drawing.");
            var reason = Eligible(index, false, out weight);
            if (reason != HazardExclusion.None) return reason;
            var rule = plan.Rules[index];
            foreach (int child in rule.Dependencies)
            {
                if (Present(child)) continue;
                if (Eligible(child, true, out _) != HazardExclusion.None)
                {
                    weight = 0;
                    return HazardExclusion.Dependency;
                }
            }
            if (canPlace == null || canPlace(rule)) return HazardExclusion.None;
            weight = 0;
            return HazardExclusion.Space;
        }

        private HazardExclusion Eligible(int index, bool required, out int weight)
        {
            var rule = plan.Rules[index];
            weight = 0;
            if (plan.Level < rule.MinimumLevel) return HazardExclusion.Level;
            if (plan.Tier < rule.MinimumTier) return HazardExclusion.Tier;
            int value = required ? 1 : rule.WeightAt(plan.Level);
            if (plan.Stage != null) value = plan.Stage.Weight(rule, value, Index, plan);
            if (value == 0) return HazardExclusion.Weight;
            if (!required && rule.Cost > Remaining) return HazardExclusion.Cost;
            if (rule.Cost == 0 && placedOptional) return HazardExclusion.Quota;
            if (occurrences[index] >= rule.MaximumPerSegment) return HazardExclusion.Quota;
            // lastUsed is one-based. Multiple picks in the same segment obey the local quota.
            if (!plan.AllowedAtSeam(index, Index)) return HazardExclusion.Cooldown;
            if (lastUsed[index] > 0 && lastUsed[index] != Index + 1 &&
                Index + 1 - lastUsed[index] <= rule.CooldownSegments)
                return HazardExclusion.Cooldown;
            weight = value;
            return HazardExclusion.None;
        }

        private void Spend(int index)
        {
            var cost = plan.Rules[index].Cost;
            occurrences[index]++;
            lastUsed[index] = Index + 1;
            if (cost == 0) placedOptional = true;
            if (cost > Remaining) Overrun = checked(Overrun + (cost - Remaining));
            Remaining = Math.Max(0, Remaining - cost);
        }

        /// <summary>Commit one affordable root and all missing companions. Only the root gets a lottery ticket.</summary>
        public bool TryDraw(out HazardDraw draw, Predicate<HazardRule> canPlace = null)
        {
            draw = default;
            // Spend risk before placing optional zero-cost inserts. They use the same
            // weighted selection and their finite quotas also apply when no risk remains.
            long total = 0, enemy = 0, optional = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                Evaluate(i, out weights[i], canPlace);
                if (plan.Rules[i].Cost == 0) { optional += weights[i]; continue; }
                total += weights[i];
                if (plan.Stage?.SeparateFamilies == true && plan.Stage.IsEnemy(plan.Rules[i].Id)) enemy += weights[i];
            }
            if (total > 0 && optional > 0)
            {
                for (int i = 0; i < weights.Length; ++i)
                    if (plan.Rules[i].Cost == 0) weights[i] = 0;
            }
            else if (total == 0) total = optional;
            if (total > int.MaxValue) throw new InvalidOperationException("Reduce the sum of eligible weights.");
            // Choose the family after all placement checks. Catalogue length cannot bias family odds.
            if (plan.Stage?.SeparateFamilies == true && enemy > 0 && enemy < total)
            {
                bool chooseEnemy = random.Next(100) < plan.Stage.EnemyPercent;
                for (int i = 0; i < weights.Length; ++i)
                    if (plan.Stage.IsEnemy(plan.Rules[i].Id) != chooseEnemy) weights[i] = 0;
                total = chooseEnemy ? enemy : total - enemy;
            }
            TotalWeight = (int)total;
            if (total == 0) return false;

            int ticket = random.Next(TotalWeight);
            int cursor = ticket;
            for (int i = 0; i < weights.Length; i++)
            {
                cursor -= weights[i];
                if (cursor >= 0) continue;

                HazardRule rule = plan.Rules[i];
                Spend(i);
                foreach (int child in rule.Dependencies)
                    if (!Present(child)) Spend(child);
                draw = new HazardDraw(rule, ticket, TotalWeight, weights[i]);
                return true;
            }

            throw new InvalidOperationException("Invalid weighted interval.");
        }
    }
}
