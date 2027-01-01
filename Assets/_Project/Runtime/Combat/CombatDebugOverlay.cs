using UnityEngine;

namespace SphereCorridor.Combat
{
    /// <summary>Displays stable combat state without flooding the Console every frame.</summary>
    public sealed class CombatDebugOverlay : MonoBehaviour
    {
        [SerializeField] private Health playerHealth;
        [SerializeField] private PlayerWeaponController weapon;

        /// <summary>Assigns the generated player combat components.</summary>
        public void Configure(Health health, PlayerWeaponController weaponController)
        {
            playerHealth = health;
            weapon = weaponController;
        }

        /// <summary>Draws only in Editor and Development Builds.</summary>
        private void OnGUI()
        {
            if (playerHealth != null && playerHealth.IsProtected && !playerHealth.HasSpawnProtection)
            {
                GUI.Box(new Rect(Screen.width * 0.5f - 115f, 20f, 230f, 32f),
                    $"HIT   |   Integrity {playerHealth.CurrentHealth:0.##}/{playerHealth.MaximumHealth:0.##}");
            }

            if (!Debug.isDebugBuild || playerHealth == null || weapon == null)
            {
                return;
            }

            GUILayout.BeginArea(new Rect(20f, 280f, 470f, 135f), GUI.skin.box);
            GUILayout.Label("COMBAT DIAGNOSTICS");
            GUILayout.Label($"Integrity: {playerHealth.CurrentHealth:0.##}/{playerHealth.MaximumHealth:0.##}");
            WeaponDefinition definition = weapon.Definition;
            GUILayout.Label($"Weapon: {(definition != null ? definition.StableId : "unavailable")}");
            GUILayout.Label($"Mode: {(definition != null ? definition.FireMode.ToString() : "unavailable")}");
            GUILayout.Label($"Shots fired: {weapon.ShotsFired}");
            GUILayout.Label(playerHealth.HasSpawnProtection ? "Respawn protection" :
                playerHealth.IsProtected ? "HIT  |  Temporary protection" :
                playerHealth.IsDead ? "Integrity depleted" : "Ready");
            GUILayout.EndArea();
        }
    }
}
