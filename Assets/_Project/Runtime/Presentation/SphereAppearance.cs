using System;
using UnityEngine;

namespace SphereCorridor.Presentation
{
    [Flags]
    public enum ArmorPlates
    {
        None = 0,
        Near01 = 1, Near02 = 2, Near03 = 4, Near04 = 8,
        Near05 = 16, Near06 = 32, Near07 = 64, Near08 = 128,
        Far01 = 256, Far02 = 512, Far03 = 1024, Far04 = 2048,
        Far05 = 4096, Far06 = 8192, Far07 = 16384, Far08 = 32768
    }

    [Flags]
    public enum RingSections { None = 0, Port = 1, Starboard = 2, Rear = 4 }

    /// <summary>Shared visual recipe. The front carrier is always installed.</summary>
    [CreateAssetMenu(menuName = "Sphere Corridor/Sphere Appearance")]
    public sealed class SphereAppearance : ScriptableObject
    {
        public const int PlateCount = 16;

        [SerializeField] private Material ceramic;
        [SerializeField] private Material graphite;
        [SerializeField] private Material accent;
        [SerializeField] private Material trim;
        [SerializeField] private ArmorPlates graphitePlates;
        [Tooltip("Accent takes priority when the same plate appears in both lists.")]
        [SerializeField] private ArmorPlates accentPlates;
        [SerializeField] private RingSections sections;

        public Material Trim => trim;
        public bool IsValid => ceramic != null && graphite != null && accent != null && trim != null;
        public bool Includes(RingSections section) => (sections & section) == section;

        /// <summary>Near 01–08 followed by Far 01–08, in model order.</summary>
        public Material PlateMaterial(int index)
        {
            if (index < 0 || index >= PlateCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            var plate = (ArmorPlates)(1 << index);
            if ((accentPlates & plate) != 0)
            {
                return accent;
            }

            return (graphitePlates & plate) != 0 ? graphite : ceramic;
        }
    }
}
