using System.Collections.Generic;
using UnityEngine;

namespace SphereCorridor.Enemies
{
    /// <summary>One roster per assembled segment. Only the original two shooters share a firing window.</summary>
    internal sealed class SquadTactics
    {
        private readonly List<SentryController> members;
        private SentryController lastShooter;
        private float switchAt;
        private bool coordinated;

        internal SquadTactics(List<SentryController> members) => this.members = members;

        internal void Register(SentryController unit)
        {
            if (unit.Role == SquadRole.Coordinator) coordinated = true;
        }

        private SentryController Find(SquadRole role)
        {
            foreach (var member in members)
                if (member != null && member.Active && member.Role == role) return member;
            return null;
        }

        // A coordinator hands off to the other weapon. Losing it slows both units,
        // never allowing a new double shot as a side effect of destroying the leader.
        internal bool CanStart(SentryController unit, float now)
        {
            if (!coordinated) return true;
            bool otherAlive = false;
            foreach (var ally in members)
            {
                if (ally == null || ally == unit || !ally.Active || ally.Role != SquadRole.Armed) continue;
                if (ally.Locked || ally.Ramming || ally.LiveShots > 0) return false;
                otherAlive = true;
            }
            if (!otherAlive || lastShooter == null) return true;
            bool linked = Find(SquadRole.Coordinator) != null;
            float delay = linked ? (lastShooter == unit ? 1.65f : .25f) : 1.9f;
            return now >= switchAt + delay;
        }

        internal void Fired(SentryController shooter)
        {
            if (!coordinated) return;
            lastShooter = shooter;
            switchAt = Time.fixedTime;
        }

        internal SentryController Partner(SentryController helper)
        {
            SentryController nearest = null;
            float best = helper.Range * helper.Range;
            foreach (var ally in members)
            {
                if (ally == null || !ally.Active || ally.Role != SquadRole.Armed || ally.HullHealth.IsDead) continue;
                if (helper.Role == SquadRole.Scout && ally.Style != PatrolStyle.Hunt) continue;
                if (helper.Role == SquadRole.Support && ally.HullHealth.CurrentHealth >= ally.HullHealth.MaximumHealth) continue;
                float squared = (helper.transform.position - ally.transform.position).sqrMagnitude;
                if (squared > best) continue;
                if (helper.Role == SquadRole.Coordinator && ally.Locked) return ally;
                best = squared;
                nearest = ally;
            }
            return nearest;
        }
    }
}
