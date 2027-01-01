using Stat = SphereCorridor.Corridor.Generation.ElementParameter;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Combat;
using SphereCorridor.Movement;
using UnityEngine;

namespace SphereCorridor.Enemies
{
    public sealed class SentryDrone : SentryController
    {
        private PlayerMovementMotor motor;
        private float patrolTime;

        public override void Bind(Health target, Camera gameplayCamera)
        {
            base.Bind(target, gameplayCamera);
            motor = target != null ? target.GetComponent<PlayerMovementMotor>() : null;
        }

        protected override bool Hear(out Vector3 sound)
        {
            sound = default;
            return motor != null && motor.Contact != null && motor.Contact.HeardAt(Anchor, out sound);
        }

        protected override void Patrol(Rigidbody source, Vector3 home, bool alerted, Vector3 sound)
        {
            if (Style == PatrolStyle.Blink) return;
            float radius = PatrolSpan;
            float speed = Stats?[Stat.PatrolSpeed] ?? Settings.PatrolSpeed;
            if (!alerted) patrolTime += Time.fixedDeltaTime;
            if (Style == PatrolStyle.Crawler && !alerted)
            {
                float lateral = radius * Mathf.Sin(patrolTime * speed);
                source.MovePosition(Vector3.MoveTowards(source.position, home + Vector3.forward * lateral,
                    radius * speed * Time.fixedDeltaTime));
                return;
            }
            float z = alerted ? Mathf.Clamp(sound.z - home.z, -radius, radius) :
                radius * Mathf.Sin(patrolTime * speed);
            float pace = radius * speed * (alerted ? 2f : 1f);
            source.MovePosition(Vector3.MoveTowards(source.position, home + Vector3.forward * z,
                pace * Time.fixedDeltaTime));
        }
    }
}
