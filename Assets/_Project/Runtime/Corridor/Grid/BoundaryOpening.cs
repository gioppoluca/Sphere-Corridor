using SphereCorridor.Combat;
using SphereCorridor.Presentation;
using UnityEngine;

namespace SphereCorridor.Corridor.Grid
{
    /// <summary>Local origin on the deck edge. Only the player body's centre can cross it.</summary>
    public sealed class BoundaryOpening : MonoBehaviour
    {
        public int Side { get; private set; }
        public float HalfWidth { get; private set; }
        public bool IsBreach { get; private set; }
        public bool IsOpen { get; private set; }

        private bool covered;
        private bool outward;
        internal void SetPort(bool shielding, bool firing)
        {
            covered = shielding;
            outward = firing && !shielding;
        }

        private BoxCollider gate;
        private GameObject guard;
        private GameObject marking;
        private Health player;
        private Rigidbody body;
        private Vector3 previous;
        private AudioSource vent;
        private bool announced;

        internal static BoundaryOpening Build(Transform parent, SegmentBlueprintDefinition grid, int start,
            int count, bool near, BoundaryTileDefinition tile, bool intact)
        {
            int side = near ? -1 : 1;
            float width = count * grid.CellSize;
            var root = new GameObject($"{tile.StableId} [{start:00}] {(near ? "Near" : "Far")}");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(start * grid.CellSize + (width - grid.LengthMeters) * .5f,
                0f, side * grid.WidthMeters * .5f);
            var opening = root.AddComponent<BoundaryOpening>();
            opening.Side = side;
            opening.HalfWidth = width * .5f;
            opening.IsBreach = tile.ExposesEdge;
            opening.marking = FloorMarking.Opening(root.transform, tile, side, opening.HalfWidth).gameObject;
            opening.marking.SetActive(false);
            if (!opening.IsBreach)
            {
                // A separate collider: admitting a round never suppresses a post, sill or intact plate.
                opening.gate = root.AddComponent<BoxCollider>();
                opening.gate.center = new Vector3(0, tile.Height * .5f, side * (.5f * tile.Thickness + BoundaryGeometry.CoverSetback));
                opening.gate.size = new Vector3(width, tile.Height, tile.Thickness);
                opening.gate.enabled = false;
            }
            else
            {
                if (intact)
                {
                    opening.guard = new GameObject("Removable vehicle guide");
                    opening.guard.transform.SetParent(root.transform, false);
                    opening.guard.layer = LayerMask.NameToLayer("Ignore Raycast");
                    var box = opening.guard.AddComponent<BoxCollider>();
                    box.center = new Vector3(0, 2, side * .25f);
                    box.size = new Vector3(width, 6, .5f);
                }
                if (tile.BreachCue != null)
                {
                    opening.vent = root.AddComponent<AudioSource>();
                    opening.vent.playOnAwake = false;
                    opening.vent.clip = tile.BreachCue;
                    opening.vent.volume = .65f;
                    opening.vent.panStereo = side * .35f;
                }
            }
            opening.enabled = false;
            if (!intact) opening.Open();
            return opening;
        }

        public bool Admits(Vector3 direction)
        {
            if (!IsOpen || covered) return false;
            float normal = Vector3.Dot(transform.forward, direction);
            return IsBreach || OpeningGeometry.Inbound(normal, Side) ||
                (outward && OpeningGeometry.Inbound(-normal, Side));
        }

        internal void Bind(Health target)
        {
            player = target;
            body = target == null ? null : target.GetComponent<Rigidbody>();
            enabled = IsOpen && IsBreach && body != null;
            if (enabled) previous = transform.InverseTransformPoint(body.position);
        }

        internal void Open()
        {
            IsOpen = true;
            if (guard != null) guard.SetActive(false);
            if (gate != null) gate.enabled = true;
            marking.SetActive(true);
            Bind(player);
        }

        internal void Announce()
        {
            if (announced || vent == null) return;
            announced = true;
            vent.Play();
        }

        private void FixedUpdate()
        {
            if (body == null || player == null) return;
            Vector3 point = transform.InverseTransformPoint(body.position);
            bool crossed = OpeningGeometry.CrossesEdge(previous.x, previous.z * Side,
                point.x, point.z * Side, HalfWidth);
            previous = point;
            if (crossed && !player.IsDead)
                player.ForceDeath(gameObject, CombatFaction.Environment, null);
        }
    }
}
