using Stat = SphereCorridor.Corridor.Generation.ElementParameter;
using SphereCorridor.Corridor.Generation;
using UnityEngine;

namespace SphereCorridor.Corridor.Grid
{
    /// <summary>The moving box belongs to the gate. Its sill and countdown stay on the deck.</summary>
    public sealed class RetractingGate : MonoBehaviour
    {
        internal HazardIndicators Indicators { get; set; }
        private readonly Collider[] overlaps = new Collider[16];
        private readonly GameObject[] bars = new GameObject[6];
        private GateCycle cycle;
        private Rigidbody body;
        private Vector3 closedLocal;
        private Vector3 clearance;
        private float travel;
        private int displayed = -1;
        private bool heldOpen;
        public float HalfWidth => clearance.z;
        public string Cue => cycle.Closed ? "BARRIERA CHIUSA" : cycle.Opening ? "BARRIERA IN DISCESA" :
            cycle.Closing || cycle.Warning ? "BARRIERA IN RISALITA" : "BARRIERA APERTA";
        private string NextPhase => cycle.Closed ? "Discesa" : cycle.Opening ? "Apertura" :
            cycle.Closing ? "Chiusura" : "Risalita";
        public string Clock => heldOpen ? "Risalita sospesa" : $"{NextPhase} fra {cycle.Remaining:0.0} s";

        public void Configure(SegmentPlaceableDefinition settings, ElementStats stats = null)
        {
            closedLocal = transform.localPosition;
            travel = settings.LocalScale.y + 0.05f;
            clearance = settings.LocalScale * 0.5f + new Vector3(0.5f, 0.45f, 0.35f);
            cycle = new GateCycle(stats?[Stat.ClosedTime] ?? settings.ClosedSeconds, stats?[Stat.TravelTime] ?? settings.TravelSeconds,
                stats?[Stat.OpenTime] ?? settings.OpenSeconds, stats?[Stat.Warning] ?? settings.WarningSeconds);
            body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            if (settings.GateSill == null || settings.GateSignal == null)
            {
                return;
            }

            Transform sill = Instantiate(settings.GateSill, transform.parent, false).transform;
            sill.name = "Gate Sill";
            sill.localPosition = closedLocal - Vector3.up * (settings.LocalScale.y * 0.5f);
            sill.localRotation = transform.localRotation;
            for (int i = 0; i < bars.Length; i++)
            {
                bars[i] = Instantiate(settings.GateSignal, sill, false);
                bars[i].transform.localPosition = new Vector3(i < 3 ? -0.563f : 0.563f, 0.035f, (i % 3 - 1) * 1.055f);
            }
            ShowSignals();
        }

        private void FixedUpdate()
        {
            if (cycle == null)
            {
                return;
            }

            Transform parent = transform.parent;
            bool occupied = cycle.CheckPassage && PassageOccupied(parent.TransformPoint(closedLocal));
            cycle.Step(Time.fixedDeltaTime, occupied);
            heldOpen = occupied && cycle.Warning;
            body.MovePosition(parent.TransformPoint(closedLocal + Vector3.down * (travel * cycle.OpenFraction)));
            ShowSignals();
        }

        private bool PassageOccupied(Vector3 center)
        {
            int count = Physics.OverlapBoxNonAlloc(center, clearance, overlaps, body.rotation,
                Physics.AllLayers, QueryTriggerInteraction.Ignore);
            if (count == overlaps.Length)
            {
                return true;
            }
            for (int i = 0; i < count; i++)
            {
                Rigidbody other = overlaps[i].attachedRigidbody;
                if (other != null && other != body)
                {
                    return true;
                }
            }
            return false;
        }

        private void ShowSignals()
        {
            int count = Indicators?.Animations != false ? cycle.SignalCount :
                cycle.Warning || cycle.Closing || cycle.Closed ? 3 : 0;
            if (displayed == count || bars[0] == null)
            {
                return;
            }
            displayed = count;
            for (int i = 0; i < bars.Length; i++)
            {
                bars[i].SetActive(i % 3 < count);
            }
        }
    }
}
