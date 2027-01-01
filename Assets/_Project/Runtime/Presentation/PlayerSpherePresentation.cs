using SphereCorridor.Combat;
using UnityEngine;

namespace SphereCorridor.Presentation
{
    /// <summary>Visual state only. The motor owns rolling and the weapon owns firing.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerSpherePresentation : MonoBehaviour
    {
        [SerializeField] private SphereAppearance appearance;
        [Tooltip("Seconds after a successful shot. Set to zero to disable the pulse.")]
        [SerializeField, Range(0f, 0.2f)] private float pulseDuration = 0.07f;
        [SerializeField, HideInInspector] private PlayerWeaponController weapon;
        [SerializeField, HideInInspector] private MeshRenderer[] plates;
        [SerializeField, HideInInspector] private MeshRenderer[] trim;
        [SerializeField, HideInInspector] private GameObject port;
        [SerializeField, HideInInspector] private GameObject starboard;
        [SerializeField, HideInInspector] private GameObject rear;
        [SerializeField, HideInInspector] private GameObject channel;

        private int observedShots;
        private float pulseEnd;
        private SphereAppearance applied;

        public SphereAppearance Appearance => appearance;
        public bool PulseEnabled => pulseDuration > 0f;

        public void Bind(PlayerWeaponController controller, MeshRenderer[] armor, MeshRenderer[] edges,
            GameObject portArc, GameObject starboardArc, GameObject rearArc, GameObject pulse)
        {
            weapon = controller;
            plates = armor;
            trim = edges;
            port = portArc;
            starboard = starboardArc;
            rear = rearArc;
            channel = pulse;
            channel.SetActive(false);
        }

        public bool ApplyAppearance(SphereAppearance profile)
        {
            if (profile == null || !profile.IsValid || weapon == null || port == null || starboard == null ||
                rear == null || channel == null || !Complete(plates, SphereAppearance.PlateCount) || !Complete(trim, 24))
            {
                return false;
            }

            for (int i = 0; i < plates.Length; i++)
            {
                plates[i].sharedMaterial = profile.PlateMaterial(i);
            }

            foreach (MeshRenderer edge in trim)
            {
                edge.sharedMaterial = profile.Trim;
            }

            port.SetActive(profile.Includes(RingSections.Port));
            starboard.SetActive(profile.Includes(RingSections.Starboard));
            rear.SetActive(profile.Includes(RingSections.Rear));
            appearance = profile;
            applied = profile;
            return true;
        }

        private static bool Complete(MeshRenderer[] parts, int count)
        {
            if (parts == null || parts.Length != count)
            {
                return false;
            }

            foreach (MeshRenderer part in parts)
            {
                if (part == null)
                {
                    return false;
                }
            }

            return true;
        }

        private readonly GameObject[] modules = new GameObject[RingArsenal.Count];
        private readonly LineRenderer[] flashes = new LineRenderer[RingArsenal.Count];
        private readonly float[] flashEnd = new float[RingArsenal.Count];

        private void RefreshModules()
        {
            if (!weapon.HasArsenal) return;
            for (int i = 0; i < modules.Length; ++i) Replace(i, weapon.Equipped(i));
        }

        private void Replace(int slot, RingWeapon kind)
        {
            if (modules[slot] != null)
            {
                modules[slot].SetActive(false);
                Destroy(modules[slot]);
                modules[slot] = null;
            }
            if (kind == RingWeapon.Empty) return;
            var model = Instantiate(weapon.Arsenal.Module(kind), weapon.Socket(slot), false);
            model.transform.localRotation = Quaternion.Euler(0, 90, 0);
            model.transform.localPosition = Vector3.zero;
            modules[slot] = model;
        }

        private void Flash(int slot)
        {
            if (!PulseEnabled || !weapon.HasArsenal) return;
            var gun = slot == 0 ? weapon.ActiveWeapon : weapon.Arsenal.Gun(weapon.Equipped(slot));
            if (gun == null) gun = weapon.ActiveWeapon;
            var line = flashes[slot] ??= ShotTrace.Stroke(weapon.Socket(slot), "Muzzle pulse");
            line.positionCount = 2;
            line.sharedMaterial = gun.Tracer;
            line.SetPosition(0, Vector3.up * .105f);
            line.SetPosition(1, Vector3.forward * .205f);
            line.endWidth = .01f;
            flashEnd[slot] = Time.time + pulseDuration;
            line.enabled = true;
        }

        private void OnEnable()
        {
            if (!ApplyAppearance(appearance))
            {
                Debug.LogError("Check sphere profile and visual bindings.", this);
                enabled = false;
                return;
            }

            observedShots = weapon.ShotsFired;
            weapon.ModuleChanged += Replace;
            weapon.Emitted += Flash;
            RefreshModules();
            pulseEnd = 0f;
            channel.SetActive(false);
        }

        private void LateUpdate()
        {
            if (appearance != applied && !ApplyAppearance(appearance))
            {
                appearance = applied;
                Debug.LogWarning("Cannot apply sphere profile. Keeping previous appearance.", this);
            }

            if (weapon.ShotsFired != observedShots)
            {
                observedShots = weapon.ShotsFired;
                pulseEnd = Time.time + pulseDuration;
            }

            for (int i = 0; i < flashes.Length; ++i)
            {
                var line = flashes[i];
                if (line == null || !line.enabled) continue;
                if (!PulseEnabled || flashEnd[i] <= Time.time) line.enabled = false;
                else line.startWidth = .13f * (flashEnd[i] - Time.time) / pulseDuration;
            }
            bool lit = PulseEnabled && Time.time < pulseEnd;
            if (channel.activeSelf != lit)
            {
                channel.SetActive(lit);
            }
        }

        private void OnDisable()
        {
            if (weapon != null)
            {
                weapon.ModuleChanged -= Replace;
                weapon.Emitted -= Flash;
            }
            foreach (var flash in flashes) if (flash != null) flash.enabled = false;
            if (channel != null)
            {
                channel.SetActive(false);
            }
        }
    }
}
