using System;
using System.IO;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Foundation;
using SphereCorridor.Movement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SphereCorridor.Editor
{
    /// <summary>
    /// Creates the first real segment catalog from four distinct matrix recipes and
    /// connects it to the finite planner. This is authored content, not procedural
    /// layout generation: the later generator selects these validated building blocks.
    /// </summary>
    public static class M23SegmentCatalogSetup
    {
        private const int CurrentRevision = 7;
        private const int LengthCells = 20;
        private const int WidthCells = 6;
        private const float CellSize = 2f;
        private const string LogSubsystem = "M2.3Setup";
        private const string SegmentDirectory = "Assets/_Project/Definitions/Segments";
        private const string GenerationDirectory = "Assets/_Project/Definitions/Generation";
        private const string GridPrefabPath = "Assets/_Project/Prefabs/Corridor/Grid/GridSegment.prefab";
        private const string RunPath = GenerationDirectory + "/StandardRun.asset";
        private const string CatalogPath = GenerationDirectory + "/CorridorCatalog.asset";
        private const string CombatSegmentPath = GameplaySetup.CombatPath;
        private const string NeutralSegmentPath = SegmentDirectory + "/ClearStraightSegment.asset";
        private const string SlalomSegmentPath = SegmentDirectory + "/BlockSlalomSegment.asset";
        private const string TargetsSegmentPath = SegmentDirectory + "/TargetGallerySegment.asset";
        private const string CombatBlueprintPath = SegmentDirectory + "/CombatGapGrid.asset";
        private const string NeutralBlueprintPath = SegmentDirectory + "/ClearStraightGrid.asset";
        private const string SlalomBlueprintPath = SegmentDirectory + "/BlockSlalomGrid.asset";
        private const string TargetsBlueprintPath = SegmentDirectory + "/TargetGalleryGrid.asset";
        private const string FloorPath = SegmentDirectory + "/StandardFloor.asset";
        private const string GapPath = SegmentDirectory + "/GapFloor.asset";
        private const string WallPath = SegmentDirectory + "/StructuralWall.asset";
        private const string ImmunePath = SegmentDirectory + "/PlasmaImmuneBlock.asset";
        private const string VulnerablePath = SegmentDirectory + "/PlasmaVulnerableTarget.asset";

        private static readonly string[] AllSegmentIds =
        {
            "clear_straight",
            "block_slalom",
            "target_gallery",
            "combat_gap"
        };

        [MenuItem("Tools/Sphere Corridor/Gameplay/Create Missing Content")]
        public static void ApplySegmentCatalogSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            M22FiniteRunSetup.ApplyFiniteRunSetup();
            BootstrapPlayModeSetup.Configure();
            Directory.CreateDirectory(SegmentDirectory);
            Directory.CreateDirectory(GenerationDirectory);
            AssetDatabase.Refresh();

            Scene gameplayScene = EditorSceneManager.OpenScene(SceneIds.GameplayPath, OpenSceneMode.Single);
            GameObject labRoot = GameplaySetup.FindLevel(gameplayScene);
            if (labRoot == null)
            {
                AppLog.Error(LogSubsystem, "The generated gameplay laboratory root was not found.");
                return;
            }

            MovementLabRevision revision = labRoot.GetComponent<MovementLabRevision>();
            if (revision != null && revision.Revision >= CurrentRevision)
            {
                AppLog.Info(LogSubsystem, "M2.3 segment catalog setup is already current.", labRoot);
                return;
            }

            if (!TryLoadSharedAssets(
                    out FloorTileDefinition floor,
                    out FloorTileDefinition gap,
                    out BoundaryTileDefinition wall,
                    out SegmentPlaceableDefinition immune,
                    out SegmentPlaceableDefinition vulnerable,
                    out GameObject gridPrefab,
                    out CorridorRunDefinition run))
            {
                return;
            }

            SegmentBlueprintDefinition neutralBlueprint = EnsureAsset<SegmentBlueprintDefinition>(NeutralBlueprintPath);
            SegmentBlueprintDefinition slalomBlueprint = EnsureAsset<SegmentBlueprintDefinition>(SlalomBlueprintPath);
            SegmentBlueprintDefinition targetsBlueprint = EnsureAsset<SegmentBlueprintDefinition>(TargetsBlueprintPath);
            SegmentBlueprintDefinition combatBlueprint = EnsureAsset<SegmentBlueprintDefinition>(CombatBlueprintPath);
            ConfigureNeutralBlueprint(neutralBlueprint, floor, wall);
            ConfigureSlalomBlueprint(slalomBlueprint, floor, wall, immune);
            ConfigureTargetsBlueprint(targetsBlueprint, floor, wall, vulnerable);
            ConfigureCombatBlueprint(combatBlueprint, floor, gap, wall, immune, vulnerable);

            CorridorSegmentDefinition neutral = EnsureAsset<CorridorSegmentDefinition>(NeutralSegmentPath);
            CorridorSegmentDefinition slalom = EnsureAsset<CorridorSegmentDefinition>(SlalomSegmentPath);
            CorridorSegmentDefinition targets = EnsureAsset<CorridorSegmentDefinition>(TargetsSegmentPath);
            CorridorSegmentDefinition combat = EnsureAsset<CorridorSegmentDefinition>(CombatSegmentPath);
            ConfigureSegment(neutral, "clear_straight", neutralBlueprint, gridPrefab,
                new SegmentChallengeVector(0.1f, 0f, 0f, 0f, 0f),
                new[] { "neutral", "recovery" }, 2.5f, 4, 0);
            ConfigureSegment(slalom, "block_slalom", slalomBlueprint, gridPrefab,
                new SegmentChallengeVector(1.2f, 0f, 0.2f, 0f, 0f),
                new[] { "movement", "obstacle" }, 1.5f, 3, 1);
            ConfigureSegment(targets, "target_gallery", targetsBlueprint, gridPrefab,
                new SegmentChallengeVector(0.2f, 0.9f, 0f, 0f, 0f),
                new[] { "combat", "target_gallery" }, 1.75f, 3, 1);
            ConfigureSegment(combat, "combat_gap", combatBlueprint, gridPrefab,
                new SegmentChallengeVector(1f, 1.2f, 0.4f, 0f, 0f),
                new[] { "movement", "combat", "gap" }, 1.25f, 3, 2);

            CorridorSegmentDefinition[] definitions = { neutral, slalom, targets, combat };
            CorridorSegmentCatalog catalog = EnsureAsset<CorridorSegmentCatalog>(CatalogPath);
            catalog.Configure(definitions);
            run.Configure(
                runSeed: run.Seed,
                runGeneratorVersion: run.GeneratorVersion,
                runContentVersion: 2,
                plannedSegmentCount: run.SegmentCount,
                tier: run.DifficultyTier,
                repeatPlannedSequence: true,
                unlockedIds: run.UnlockedContentIds);

            if (!catalog.IsValid(out string catalogReason))
            {
                AppLog.Error(LogSubsystem, $"Cannot build the M2.3 catalog: {catalogReason}", catalog);
                return;
            }

            if (!CorridorRunPlanner.TryCreatePlan(
                    run,
                    catalog.CreatePlanningSnapshot(),
                    out CorridorRunPlan plan,
                    out string planReason))
            {
                AppLog.Error(LogSubsystem, $"Cannot build the M2.3 plan: {planReason}", catalog);
                return;
            }

            CorridorSegmentStreamer streamer = labRoot.GetComponentInChildren<CorridorSegmentStreamer>(true);
            Transform player = FindDescendant(labRoot.transform, "Player Sphere");
            if (streamer == null || player == null ||
                !RebuildPreviewSegments(labRoot.transform, player.position.x, gridPrefab, plan))
            {
                AppLog.Error(LogSubsystem, "The streamer, player, or live segment root is missing.", labRoot);
                return;
            }

            streamer.ConfigurePlanning(run, catalog);
            if (revision == null)
            {
                revision = labRoot.AddComponent<MovementLabRevision>();
            }

            revision.Configure(CurrentRevision);
            MarkDirty(neutralBlueprint, slalomBlueprint, targetsBlueprint, combatBlueprint,
                neutral, slalom, targets, combat, catalog, run, streamer, revision);
            GameplaySetup.Organize(labRoot, revision);
            EditorSceneManager.MarkSceneDirty(gameplayScene);
            EditorSceneManager.SaveScene(gameplayScene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = catalog;
            AppLog.Info(
                LogSubsystem,
                $"M2.3 created automatically: {catalog.Count} matrix segment types produce " +
                $"a deterministic {plan.SegmentCount}-entry development plan.",
                catalog);
        }

        /// <summary>
        /// Checks the generated assets, planner result, and scene references. This is
        /// an optional diagnostic command; normal installation remains automatic.
        /// </summary>
        [MenuItem("Tools/Sphere Corridor/Gameplay/Validate Corridor")]
        public static void ValidateSegmentCatalogSetup()
        {
            CorridorSegmentCatalog catalog = AssetDatabase.LoadAssetAtPath<CorridorSegmentCatalog>(CatalogPath);
            CorridorRunDefinition run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(RunPath);
            if (catalog == null || run == null)
            {
                AppLog.Error(LogSubsystem, "Catalog validation failed: catalog or run asset is missing.");
                return;
            }

            if (!catalog.IsValid(out string catalogReason))
            {
                AppLog.Error(LogSubsystem, $"Catalog validation failed: {catalogReason}");
                return;
            }

            if (!CorridorRunPlanner.TryCreatePlan(
                    run,
                    catalog.CreatePlanningSnapshot(),
                    out CorridorRunPlan plan,
                    out string planReason))
            {
                AppLog.Error(LogSubsystem, $"Plan validation failed: {planReason}", catalog);
                return;
            }

            Scene scene = SceneManager.GetSceneByPath(SceneIds.GameplayPath);
            bool opened = !scene.isLoaded;
            if (opened)
            {
                scene = EditorSceneManager.OpenScene(SceneIds.GameplayPath, OpenSceneMode.Additive);
            }
            GameObject root = GameplaySetup.FindLevel(scene);
            CorridorSegmentStreamer streamer = root == null ? null : root.GetComponentInChildren<CorridorSegmentStreamer>(true);
            bool connected = streamer != null && streamer.SegmentCatalog == catalog && streamer.RunDefinition == run;
            if (opened)
            {
                EditorSceneManager.CloseScene(scene, true);
            }
            if (!connected)
            {
                AppLog.Error(LogSubsystem, "Gameplay streamer is not connected to the M2.3 catalog and run.");
                return;
            }

            AppLog.Info(LogSubsystem, $"Corridor validation passed for {plan.SegmentCount} planned entries.", catalog);
        }

        /// <summary>Creates an empty corridor whose purpose is breathing room between challenges.</summary>
        private static void ConfigureNeutralBlueprint(
            SegmentBlueprintDefinition blueprint,
            FloorTileDefinition floor,
            BoundaryTileDefinition wall)
        {
            CreateBaseMatrices(floor, wall, out FloorGridCell[] floors, out ContentGridCell[] contents,
                out BoundaryGridCell[] nearWalls, out BoundaryGridCell[] farWalls);
            blueprint.Configure("clear_straight_grid", LengthCells, WidthCells, CellSize, 2, 2, 1,
                floors, contents, nearWalls, farWalls);
        }

        /// <summary>Places alternating indestructible blocks while always leaving a lateral route.</summary>
        private static void ConfigureSlalomBlueprint(
            SegmentBlueprintDefinition blueprint,
            FloorTileDefinition floor,
            BoundaryTileDefinition wall,
            SegmentPlaceableDefinition immune)
        {
            CreateBaseMatrices(floor, wall, out FloorGridCell[] floors, out ContentGridCell[] contents,
                out BoundaryGridCell[] nearWalls, out BoundaryGridCell[] farWalls);
            SetContent(contents, 5, 1, immune);
            SetContent(contents, 8, 4, immune);
            SetContent(contents, 11, 2, immune);
            SetContent(contents, 14, 4, immune);
            blueprint.Configure("block_slalom_grid", LengthCells, WidthCells, CellSize, 2, 2, 1,
                floors, contents, nearWalls, farWalls);
        }

        /// <summary>Places several destructible plasma targets without adding traversal pressure.</summary>
        private static void ConfigureTargetsBlueprint(
            SegmentBlueprintDefinition blueprint,
            FloorTileDefinition floor,
            BoundaryTileDefinition wall,
            SegmentPlaceableDefinition vulnerable)
        {
            CreateBaseMatrices(floor, wall, out FloorGridCell[] floors, out ContentGridCell[] contents,
                out BoundaryGridCell[] nearWalls, out BoundaryGridCell[] farWalls);
            SetContent(contents, 5, 1, vulnerable);
            SetContent(contents, 8, 4, vulnerable);
            SetContent(contents, 11, 2, vulnerable);
            SetContent(contents, 14, 3, vulnerable);
            SetContent(contents, 17, 0, vulnerable);
            blueprint.Configure("target_gallery_grid", LengthCells, WidthCells, CellSize, 2, 2, 1,
                floors, contents, nearWalls, farWalls);
        }

        /// <summary>Combines one jump column with both immune and destructible content.</summary>
        private static void ConfigureCombatBlueprint(
            SegmentBlueprintDefinition blueprint,
            FloorTileDefinition floor,
            FloorTileDefinition gap,
            BoundaryTileDefinition wall,
            SegmentPlaceableDefinition immune,
            SegmentPlaceableDefinition vulnerable)
        {
            CreateBaseMatrices(floor, wall, out FloorGridCell[] floors, out ContentGridCell[] contents,
                out BoundaryGridCell[] nearWalls, out BoundaryGridCell[] farWalls);
            for (int widthIndex = 0; widthIndex < WidthCells; widthIndex++)
            {
                floors[17 * WidthCells + widthIndex] = new FloorGridCell(gap);
            }

            SetContent(contents, 12, 1, immune);
            SetContent(contents, 15, 4, vulnerable);
            blueprint.Configure("combat_gap_grid", LengthCells, WidthCells, CellSize, 2, 2, 1,
                floors, contents, nearWalls, farWalls);
        }

        /// <summary>
        /// Creates the common walkable floor and two structural wall strips. Layout
        /// methods then edit only their meaningful differences, keeping coordinates
        /// readable and preventing repeated boilerplate mistakes.
        /// </summary>
        private static void CreateBaseMatrices(
            FloorTileDefinition floor,
            BoundaryTileDefinition wall,
            out FloorGridCell[] floors,
            out ContentGridCell[] contents,
            out BoundaryGridCell[] nearWalls,
            out BoundaryGridCell[] farWalls)
        {
            floors = new FloorGridCell[LengthCells * WidthCells];
            contents = new ContentGridCell[floors.Length];
            nearWalls = new BoundaryGridCell[LengthCells];
            farWalls = new BoundaryGridCell[LengthCells];
            for (int lengthIndex = 0; lengthIndex < LengthCells; lengthIndex++)
            {
                nearWalls[lengthIndex] = new BoundaryGridCell(wall);
                farWalls[lengthIndex] = new BoundaryGridCell(wall);
                for (int widthIndex = 0; widthIndex < WidthCells; widthIndex++)
                {
                    floors[lengthIndex * WidthCells + widthIndex] = new FloorGridCell(floor);
                }
            }
        }

        /// <summary>Writes one placeable at the centre of the requested matrix cell.</summary>
        private static void SetContent(
            ContentGridCell[] contents,
            int lengthIndex,
            int widthIndex,
            SegmentPlaceableDefinition definition)
        {
            contents[lengthIndex * WidthCells + widthIndex] = new ContentGridCell(definition);
        }

        /// <summary>
        /// Connects one blueprint to the generic prefab and assigns its selection
        /// policy. Every type must appear once; cooldown and following rules prevent
        /// identical challenge types from appearing directly beside themselves.
        /// </summary>
        private static void ConfigureSegment(
            CorridorSegmentDefinition segment,
            string id,
            SegmentBlueprintDefinition blueprint,
            GameObject prefab,
            SegmentChallengeVector challenge,
            string[] tags,
            float weight,
            int maximumAppearances,
            int cooldown)
        {
            segment.Configure(id, blueprint.LengthMeters, prefab);
            segment.ConfigureBlueprint(blueprint, prefab);
            segment.ConfigureGenerationRules(
                challenge,
                tags,
                0,
                3,
                weight,
                requiredAppearances: 1,
                appearanceLimit: maximumAppearances,
                repeatCooldown: cooldown,
                allowedNextIds: ExcludeId(AllSegmentIds, id));
        }

        /// <summary>Creates a new ID array without the current segment type.</summary>
        private static string[] ExcludeId(string[] ids, string excludedId)
        {
            string[] result = new string[ids.Length - 1];
            int resultIndex = 0;
            for (int index = 0; index < ids.Length; index++)
            {
                if (!string.Equals(ids[index], excludedId, StringComparison.Ordinal))
                {
                    result[resultIndex++] = ids[index];
                }
            }

            return result;
        }

        /// <summary>
        /// Replaces the saved preview with the first plan window. Mixed definitions
        /// can have different lengths, so placement advances by actual edge positions.
        /// </summary>
        private static bool RebuildPreviewSegments(
            Transform labRoot,
            float playerX,
            GameObject gridPrefab,
            CorridorRunPlan plan)
        {
            Transform instancesRoot = FindDescendant(labRoot, "Live Corridor Segments");
            if (instancesRoot == null || plan.SegmentCount < 3)
            {
                return false;
            }

            for (int index = instancesRoot.childCount - 1; index >= 0; index--)
            {
                UnityEngine.Object.DestroyImmediate(instancesRoot.GetChild(index).gameObject);
            }

            float nextStartX = plan.FirstEdge(playerX);
            for (int index = 0; index < 3; index++)
            {
                CorridorSegmentDefinition definition = plan.GetSegment(index);
                GameObject preview = (GameObject)PrefabUtility.InstantiatePrefab(gridPrefab, instancesRoot);
                preview.transform.position = new Vector3(nextStartX + definition.Length * 0.5f, 0f, 0f);
                if (!preview.GetComponent<CorridorSegmentInstance>().Configure(definition, index))
                {
                    AppLog.Error(LogSubsystem, $"Could not build preview for '{definition.SegmentId}'.", preview);
                    return false;
                }
                nextStartX += definition.Length;
            }

            AppLog.Info(LogSubsystem, "Rebuilt the three preview instances from the finite plan.", instancesRoot);
            return true;
        }

        /// <summary>Loads the assets produced by M2.1/M2.2 and reports one clear dependency error.</summary>
        private static bool TryLoadSharedAssets(
            out FloorTileDefinition floor,
            out FloorTileDefinition gap,
            out BoundaryTileDefinition wall,
            out SegmentPlaceableDefinition immune,
            out SegmentPlaceableDefinition vulnerable,
            out GameObject gridPrefab,
            out CorridorRunDefinition run)
        {
            floor = AssetDatabase.LoadAssetAtPath<FloorTileDefinition>(FloorPath);
            gap = AssetDatabase.LoadAssetAtPath<FloorTileDefinition>(GapPath);
            wall = AssetDatabase.LoadAssetAtPath<BoundaryTileDefinition>(WallPath);
            immune = AssetDatabase.LoadAssetAtPath<SegmentPlaceableDefinition>(ImmunePath);
            vulnerable = AssetDatabase.LoadAssetAtPath<SegmentPlaceableDefinition>(VulnerablePath);
            gridPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GridPrefabPath);
            run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(RunPath);
            if (floor == null || gap == null || wall == null || immune == null || vulnerable == null ||
                gridPrefab == null || run == null)
            {
                AppLog.Error(LogSubsystem, "M2.1/M2.2 assets are incomplete; M2.3 setup stopped.");
                return false;
            }

            return true;
        }

        /// <summary>Finds a named generated descendant without a scene-wide runtime search.</summary>
        private static Transform FindDescendant(Transform root, string objectName)
        {
            if (root == null || root.name == objectName)
            {
                return root;
            }

            for (int index = 0; index < root.childCount; index++)
            {
                Transform found = FindDescendant(root.GetChild(index), objectName);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        /// <summary>Returns an existing stable asset or creates it once at the requested path.</summary>
        private static T EnsureAsset<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            AppLog.Info(LogSubsystem, $"Created M2.3 definition '{path}'.", asset);
            return asset;
        }

        /// <summary>Marks all generated objects before one shared scene/asset save.</summary>
        private static void MarkDirty(params UnityEngine.Object[] objects)
        {
            for (int index = 0; index < objects.Length; index++)
            {
                if (objects[index] != null)
                {
                    EditorUtility.SetDirty(objects[index]);
                }
            }
        }
    }
}
