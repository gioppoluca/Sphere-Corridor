namespace SphereCorridor.Corridor.Generation
{
    /// <summary>Presentation only. One instance per course shared by live and cached segments.</summary>
    public sealed class HazardIndicators
    {
        private readonly bool warnings;
        private readonly bool timers, animations;
        private bool? showWarnings;
        private bool? showTimers, animate;
        public bool Animations => animate ?? animations;
        public bool Warnings => showWarnings ?? warnings;
        public bool Timers => showTimers ?? timers;

        public HazardIndicators(bool warnings, bool timers, bool animations = true)
        {
            this.warnings = warnings;
            this.timers = timers;
            this.animations = animations;
        }

        public string Status => $"hazard.hints {(showWarnings.HasValue ? "manual" : "auto")} | " +
            $"warnings {(Warnings ? "on" : "off")} | timers {(Timers ? "on" : "off")} | animations {(Animations ? "on" : "off")}";

        public string SetMode(string mode)
        {
            switch (mode?.Trim().ToLowerInvariant())
            {
                case "auto": showWarnings = showTimers = animate = null; break;
                case "on": showWarnings = showTimers = animate = true; break;
                case "off": showWarnings = showTimers = animate = false; break;
                case "warnings": showWarnings = animate = true; showTimers = false; break;
                case "timers": showWarnings = animate = false; showTimers = true; break;
                case "animations": showWarnings = showTimers = false; animate = true; break;
                case "status": break;
                default: return "hazard.hints auto | on | off | warnings | timers | animations | status";
            }
            return Status;
        }
    }
}
