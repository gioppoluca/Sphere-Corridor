using SphereCorridor.Progression;
using UnityEngine;

namespace SphereCorridor.Combat
{
    public sealed class BonusPickup : MonoBehaviour
    {
        private RunBonuses owner;
        private BonusRule rule;
        private Transform icon;
        public string Id => rule.Id;

        internal void Initialize(RunBonuses recipient, BonusRule bonus)
        {
            owner = recipient;
            rule = bonus;
            icon = Instantiate(bonus.Model, transform, false).transform;
        }

        private void Update()
        {
            float wave = Mathf.Sin(Time.time * 3f);
            icon.localPosition = Vector3.up * (.09f * wave);
            icon.localRotation = Quaternion.Euler(30f, 15f * wave, 0f);
        }

        private void OnTriggerEnter(Collider other) => TryCollect(other);
        private void OnTriggerStay(Collider other) => TryCollect(other);

        private void TryCollect(Collider other)
        {
            if (owner == null || other.attachedRigidbody == null ||
                other.attachedRigidbody.gameObject != owner.gameObject || !owner.Collect(rule)) return;
            owner = null;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
