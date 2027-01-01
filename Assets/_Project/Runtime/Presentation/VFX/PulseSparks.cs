using SphereCorridor.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace SphereCorridor.Presentation.VFX
{
    // Pool-owned, so an impact survives the projectile's immediate return.
    internal sealed class PulseSparks
    {
        private readonly ParticleSystem particles;
        private readonly ParticleSystemRenderer renderer;

        public PulseSparks(Transform owner)
        {
            var node = new GameObject("Pulse impacts");
            node.transform.SetParent(owner, false);
            particles = node.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 128;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;
            renderer = node.GetComponent<ParticleSystemRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.4f;
            renderer.velocityScale = .025f;
        }

        public void Clear() => particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        public void Play(Vector3 point, Vector3 direction, in Pulse shot)
        {
            renderer.sharedMaterial = shot.Light;
            if (!particles.isPlaying) particles.Play();
            var basis = Quaternion.FromToRotation(Vector3.forward, direction);
            for (int i = 0; i < shot.Tier.sparks; ++i)
            {
                float a = i * 2.399963f;
                var velocity = new Vector3(Mathf.Cos(a), Mathf.Sin(a), -.4f - .18f * (i % 4));
                particles.Emit(new ParticleSystem.EmitParams
                {
                    position = point - direction * .025f,
                    velocity = basis * velocity * (1.7f + .5f * (i % 3)),
                    startColor = shot.Tint,
                    startSize = .06f + .012f * shot.Power,
                    startLifetime = .085f + .019f * (i % 5)
                }, 1);
            }
        }
    }
}
