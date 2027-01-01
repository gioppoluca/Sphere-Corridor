using UnityEngine;

namespace SphereCorridor.Corridor.Grid
{
    /// <summary>Marks a solid collider. The projectile owns its single return and its clock.</summary>
    public sealed class ReturnSurface : MonoBehaviour
    {
        public Material Signal { get; private set; }
        public ReturnSettings Settings { get; private set; }
        public void Configure(Material signal, ReturnSettings settings)
        {
            Signal = signal;
            Settings = settings;
        }
    }
}
