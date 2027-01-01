using System;
using System.Linq;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Foundation;
using SphereCorridor.Movement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SphereCorridor.Editor
{
    /// <summary>One entry point for upgrading the authored Gameplay scene.</summary>
    [InitializeOnLoad]
    internal static class GameplaySetup
    {
        internal const string CombatPath = "Assets/_Project/Definitions/Segments/CombatGapSegment.asset";
        private const int LayoutRevision = 8;

        static GameplaySetup()
        {
            const string key = "SphereCorridor.Gameplay.Layout8.Checked";
            if (!SessionState.GetBool(key, false))
            {
                SessionState.SetBool(key, true);
                EditorApplication.delayCall += Upgrade;
            }
        }

        internal static GameObject FindLevel(Scene scene)
        {
            return scene.GetRootGameObjects().SingleOrDefault(root => root.GetComponent<MovementLabRevision>() != null);
        }

        [MenuItem("Tools/Sphere Corridor/Gameplay/Update Layout")]
        private static void Upgrade()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += Upgrade;
                return;
            }

            Scene scene = SceneManager.GetSceneByPath(SceneIds.GameplayPath);
            bool opened = !scene.isLoaded;
            if (opened)
            {
                scene = EditorSceneManager.OpenScene(SceneIds.GameplayPath, OpenSceneMode.Additive);
            }

            try
            {
                GameObject level = FindLevel(scene);
                if (level == null || level.GetComponent<MovementLabRevision>().Revision < 7)
                {
                    AppLog.Warning("Gameplay", "Older scene. Use Gameplay > Create Missing Content to build the catalog.");
                    return;
                }

                MovementLabRevision marker = level.GetComponent<MovementLabRevision>();
                if (marker.Revision >= LayoutRevision)
                {
                    return;
                }

                if (scene.isDirty)
                {
                    AppLog.Warning("Gameplay", "Save Gameplay first, then run Gameplay > Update Layout.");
                    return;
                }

                CheckLayout(level.transform);
                CorridorContentUpgrade.Apply(level.GetComponentInChildren<CorridorSegmentStreamer>(true));
                Organize(level, marker);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    marker.Configure(7);
                    throw new InvalidOperationException("Cannot save Gameplay. Check write access and reopen the saved scene.");
                }

                AppLog.Info("Gameplay", "Corridor catalog validated and level hierarchy updated.");
            }
            finally
            {
                if (opened)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static void CheckLayout(Transform root)
        {
            foreach (string path in new[] { "Corridor Segment Streamer", "Live Corridor Segments",
                         "Player Sphere", "Combat Systems", "Main Camera", "Directional Light", "Movement Debug Overlay" })
            {
                if (root.Find(path) == null)
                {
                    throw new InvalidOperationException($"Gameplay update stopped. Missing original object '{path}'.");
                }
            }

            foreach (string group in new[] { "Actors", "Presentation", "Corridor", "Combat", "Diagnostics" })
            {
                if (root.Find(group) != null)
                {
                    throw new InvalidOperationException($"Gameplay update stopped. '{group}' already exists.");
                }
            }
        }

        internal static void Organize(GameObject level, MovementLabRevision marker)
        {
            Transform root = level.transform;
            CheckLayout(root);
            level.name = "Level";
            Transform corridor = root.Find("Corridor Segment Streamer");
            corridor.name = "Corridor";
            Transform segments = root.Find("Live Corridor Segments");
            segments.name = "Active Segments";
            segments.SetParent(corridor, true);
            foreach (CorridorSegmentInstance segment in segments.GetComponentsInChildren<CorridorSegmentInstance>(true))
            {
                if (segment.Definition != null)
                {
                    segment.RefreshName();
                    Transform geometry = segment.transform.Find("[Generated Grid]");
                    if (geometry != null)
                    {
                        geometry.name = "Geometry";
                    }
                    PrefabUtility.RecordPrefabInstancePropertyModifications(segment.gameObject);
                }
            }

            Transform actors = new GameObject("Actors").transform;
            actors.SetParent(root, false);
            root.Find("Player Sphere").SetParent(actors, true);
            Transform combat = root.Find("Combat Systems");
            combat.name = "Combat";
            Transform pool = combat.Find("Inactive Projectiles");
            if (pool != null)
            {
                pool.name = "Projectile Pool";
            }

            Transform presentation = new GameObject("Presentation").transform;
            presentation.SetParent(root, false);
            root.Find("Main Camera").SetParent(presentation, true);
            root.Find("Directional Light").SetParent(presentation, true);

            GameObject diagnostics = root.Find("Movement Debug Overlay").gameObject;
            diagnostics.name = "Diagnostics";
            CombatDebugOverlay overlay = combat.GetComponent<CombatDebugOverlay>();
            if (overlay != null)
            {
                EditorUtility.CopySerialized(overlay, diagnostics.AddComponent<CombatDebugOverlay>());
                UnityEngine.Object.DestroyImmediate(overlay);
            }

            corridor.SetSiblingIndex(0);
            actors.SetSiblingIndex(1);
            combat.SetSiblingIndex(2);
            presentation.SetSiblingIndex(3);
            diagnostics.transform.SetSiblingIndex(4);
            marker.Configure(LayoutRevision);
            EditorUtility.SetDirty(marker);
        }
    }
}
