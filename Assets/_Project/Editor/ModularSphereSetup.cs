using System;
using System.Linq;
using SphereCorridor.Combat;
using SphereCorridor.Foundation;
using SphereCorridor.Movement;
using SphereCorridor.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SphereCorridor.Editor
{
    /// <summary>Explicit, reversible installation on the authored player. Never saves the scene.</summary>
    public static class ModularSphereSetup
    {
        private const string Root = "Assets/_Project/";
        private const string Models = Root + "Art/Models/Player/";
        private const string Menu = "Tools/Sphere Corridor/Gameplay/";
        private const string Action = "Install Modular Sphere";

        [MenuItem(Menu + Action)]
        private static void InstallInGameplay()
        {
            GameObject player = Player();
            if (player == null)
            {
                return;
            }

            Install(player);
            Selection.activeGameObject = player;
        }

        [MenuItem(Menu + "Apply Sphere Appearance")]
        private static void ApplyInGameplay()
        {
            GameObject player = Player();
            if (player == null)
            {
                return;
            }

            var view = player.GetComponent<PlayerSpherePresentation>();
            if (view == null)
            {
                Debug.LogWarning("Run Install Modular Sphere first.", player);
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(player, "Apply Sphere Appearance");
            if (!view.ApplyAppearance(view.Appearance))
            {
                Debug.LogError("Check the profile, materials and sphere bindings.", player);
                return;
            }

            EditorSceneManager.MarkSceneDirty(player.scene);
        }

        private static GameObject Player()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!EditorApplication.isPlayingOrWillChangePlaymode && scene.path == SceneIds.GameplayPath)
            {
                GameObject level = GameplaySetup.FindLevel(scene);
                Transform player = level == null ? null : level.transform.Find("Actors/Player Sphere");
                if (player != null)
                {
                    return player.gameObject;
                }
            }

            Debug.LogWarning("Open Gameplay as the active scene outside Play Mode. Check Level/Actors/Player Sphere.");
            return null;
        }

        public static PlayerSpherePresentation Install(GameObject player)
        {
            Require(player != null && player.scene.IsValid() && !EditorApplication.isPlayingOrWillChangePlaymode,
                "A scene player in Edit Mode is required.");
            var existing = player.GetComponent<PlayerSpherePresentation>();
            if (existing != null)
            {
                Undo.IncrementCurrentGroup();
                int upgrade = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName("Update Equipment Ring");
                try
                {
                    InstallRingPhysics(player);
                    Undo.CollapseUndoOperations(upgrade);
                    return existing;
                }
                catch
                {
                    Undo.RevertAllDownToGroup(upgrade);
                    throw;
                }
            }

            Transform root = player.transform;
            Transform shell = root.Find("Visual Shell");
            Transform muzzle = root.Find("Plasma Muzzle");
            var weapon = player.GetComponent<PlayerWeaponController>();
            var motor = player.GetComponent<PlayerMovementMotor>();
            var feedback = player.GetComponent<PlayerLandingFeedback>();
            var body = player.GetComponent<SphereCollider>();
            Require(shell != null && muzzle != null && weapon != null && motor != null && feedback != null &&
                body != null && Mathf.Abs(body.radius - 0.6f) < 0.001f && body.center == Vector3.zero &&
                root.lossyScale == Vector3.one && root.Find("Equipment Ring") == null,
                "Unexpected player hierarchy, scale or collider.");
            Require(Reference(weapon, "muzzle") == muzzle && Reference(motor, "visualShell") == shell &&
                Reference(feedback, "visualShell") == shell && muzzle.localPosition == Vector3.right * 0.85f &&
                Vector3.Dot(muzzle.forward, root.right) > 0.999f, "Custom motor, landing or muzzle binding.");

            var filter = shell.GetComponent<MeshFilter>();
            var renderer = shell.GetComponent<MeshRenderer>();
            Require(shell.childCount == 0 && shell.localPosition == Vector3.zero &&
                shell.localRotation == Quaternion.identity && shell.localScale == Vector3.one * 1.2f &&
                shell.GetComponents<Component>().Length == 3 && filter != null && filter.sharedMesh != null &&
                IsBuiltinSphere(filter.sharedMesh) && renderer != null && renderer.sharedMaterials.Length == 1 &&
                renderer.sharedMaterial == Asset<Material>(Root + "Art/Materials/SphereShell.mat"),
                "Visual Shell was customized. Keeping existing artwork.");
            var armorModel = Asset<GameObject>(Models + "PlayerSphere.fbx");
            var ringModel = Asset<GameObject>(Models + "EquipmentRing.fbx");
            var profile = Asset<SphereAppearance>(Root + "Definitions/Appearance/CeramicFullRing.asset");
            Require(profile.IsValid, "Invalid Ceramic profile.");
            CheckModel(armorModel);
            CheckModel(ringModel);

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(Action);
            try
            {
                Undo.DestroyObjectImmediate(renderer);
                Undo.DestroyObjectImmediate(filter);
                Undo.RegisterCompleteObjectUndo(shell, Action);
                shell.localScale = Vector3.one;
                Transform armor = Copy(armorModel, shell, "Rolling Armor");
                Transform ring = Copy(ringModel, root, "Equipment Ring");

                // FBX axis conversion can mirror X. Resolve the actual emitter before assigning the sides.
                Transform emitter = Part(ring, "Pulse Emitter").transform;
                if (Center(root, emitter).x < 0f)
                {
                    Undo.RegisterCompleteObjectUndo(new Object[] { ring, armor }, Action);
                    ring.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    armor.localRotation = ring.localRotation;
                }

                Require(Vector3.Distance(Center(root, emitter), Vector3.right * 0.65f) < 0.04f,
                    "Unexpected emitter axis or export scale.");
                Transform core = Part(armor, "Energy Core").transform;
                Undo.SetTransformParent(core, shell, Action);
                RedirectMotion(motor, feedback, armor);

                Transform front = Part(ring, "Front Arc").transform;
                Transform back = Part(ring, "Rear Arc").transform;
                Transform first = Part(ring, "Side A").transform;
                Transform second = Part(ring, "Side B").transform;
                Transform port = Center(root, first).z > 0f ? first : second;
                Transform starboard = first == port ? second : first;
                Require(Center(root, port).z > 0.5f && Center(root, starboard).z < -0.5f,
                    "Unexpected lateral arc positions.");
                Undo.RegisterCompleteObjectUndo(new Object[] { port.gameObject, starboard.gameObject }, Action);
                port.name = "Port Arc";
                starboard.name = "Starboard Arc";
                Mount(root, front, "Primary", 0);
                Mount(root, front, "Forward Port", 40);
                Mount(root, front, "Forward Starboard", -40);
                Mount(root, port, "Port", 90);
                Mount(root, starboard, "Starboard", -90);
                Mount(root, back, "Aft Port", 140);
                Mount(root, back, "Aft Starboard", -140);
                Mount(root, back, "Aft", 180);

                var plates = new MeshRenderer[SphereAppearance.PlateCount];
                var trim = new MeshRenderer[24];
                for (int i = 0; i < plates.Length; i++)
                {
                    string slot = (i < 8 ? "Near " : "Far ") + (i % 8 + 1).ToString("00");
                    plates[i] = Part(armor, "Armor " + slot);
                    trim[i] = Part(armor, "Bezel " + slot);
                    if (i < 8)
                    {
                        trim[16 + i] = Part(armor, "Rolling Band " + (i + 1).ToString("00"));
                    }
                }

                var view = Undo.AddComponent<PlayerSpherePresentation>(player);
                Undo.RegisterFullObjectHierarchyUndo(player, Action);
                view.Bind(weapon, plates, trim, port.gameObject, starboard.gameObject, back.gameObject,
                    Part(ring, "Pulse Channel").gameObject);
                Require(view.ApplyAppearance(profile), "Invalid presentation bindings.");
                InstallRingPhysics(player);
                EditorUtility.SetDirty(view);
                EditorSceneManager.MarkSceneDirty(player.scene);
                Undo.CollapseUndoOperations(group);
                return view;
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
        }

        // A single rigidbody drives the sphere and four convex pieces. Each optional
        // collider follows its arc's active state, including changes made during play.
        private static void InstallRingPhysics(GameObject player)
        {
            Transform root = player.transform;
            Transform ring = root.Find("Equipment Ring");
            var weapon = player.GetComponent<PlayerWeaponController>();
            var sphere = player.GetComponent<SphereCollider>();
            Require(ring != null && weapon != null && sphere != null && player.GetComponent<Rigidbody>() != null &&
                Mathf.Approximately(sphere.radius, 0.6f) && root.lossyScale == Vector3.one &&
                ring.localPosition == Vector3.zero, "Unexpected player or ring geometry.");
            var slots = new[]
            {
                ring.Find("Front Arc/Primary Mount"), ring.Find("Front Arc/Forward Port Mount"),
                ring.Find("Port Arc/Port Mount"), ring.Find("Rear Arc/Aft Port Mount"),
                ring.Find("Rear Arc/Aft Mount"), ring.Find("Rear Arc/Aft Starboard Mount"),
                ring.Find("Starboard Arc/Starboard Mount"), ring.Find("Front Arc/Forward Starboard Mount")
            };
            var arsenal = Asset<RingArsenal>(Root + "Definitions/Combat/RingArsenal.asset");
            Require(arsenal.IsValid() && slots.All(slot => slot != null), "Incomplete ring arsenal or socket layout.");
            Undo.RegisterCompleteObjectUndo(weapon, Action);
            weapon.BindRing(arsenal, slots);
            EditorUtility.SetDirty(weapon);
            Transform emitter = Part(ring, "Pulse Emitter").transform;
            Transform muzzle = Reference(weapon, "muzzle") as Transform;
            Require(muzzle != null && muzzle.name == "Plasma Muzzle" &&
                (muzzle.parent == emitter || (muzzle.parent == root && muzzle.localPosition == Vector3.right * 0.85f)) &&
                Vector3.Dot(muzzle.forward, root.right) > 0.999f, "Custom Plasma Muzzle. Check the weapon binding.");

            // Derive the muzzle from the imported face, including any FBX axis correction.
            Bounds bounds = emitter.GetComponent<MeshFilter>().sharedMesh.bounds;
            Vector3 face = Center(root, emitter);
            Vector3 extent = bounds.extents;
            face.x += Mathf.Abs(root.InverseTransformVector(emitter.TransformVector(Vector3.right * extent.x)).x)
                + Mathf.Abs(root.InverseTransformVector(emitter.TransformVector(Vector3.up * extent.y)).x)
                + Mathf.Abs(root.InverseTransformVector(emitter.TransformVector(Vector3.forward * extent.z)).x);
            Require(Vector3.Distance(face, Vector3.right * 0.691f) < 0.002f, "Check the emitter dimensions.");

            GameObject model = Asset<GameObject>(Models + "RingCollision.fbx");
            MeshFilter[] hulls = model.GetComponentsInChildren<MeshFilter>(true);
            Require(hulls.Length == 4, "Expected four collision hulls.");
            bool changed = false;
            var assigned = new System.Collections.Generic.HashSet<Transform>();
            foreach (MeshFilter filter in hulls)
            {
                Mesh mesh = filter.sharedMesh;
                Require(mesh != null && mesh.subMeshCount == 1 && mesh.GetIndexCount(0) <= 255u * 3u, "Missing or oversized ring hull.");
                Vector3 center = root.InverseTransformPoint(ring.TransformPoint(
                    model.transform.InverseTransformPoint(filter.transform.TransformPoint(mesh.bounds.center))));
                string label = Mathf.Abs(center.x) > Mathf.Abs(center.z)
                    ? (center.x > 0f ? "Front Arc" : "Rear Arc")
                    : (center.z > 0f ? "Port Arc" : "Starboard Arc");
                Transform arc = Part(ring, label).transform;
                Require(assigned.Add(arc) && Vector3.Distance(Center(root, arc), center) < 0.05f &&
                    Vector3.Distance(arc.localScale, filter.transform.localScale) < 0.001f &&
                    Quaternion.Angle(arc.localRotation, filter.transform.localRotation) < 0.1f &&
                    Vector3.Distance(arc.localPosition, filter.transform.localPosition) < 0.001f,
                    "Collision export does not match " + label);
                Transform current = arc.Find("Collision");
                if (current != null)
                {
                    var existing = current.GetComponent<MeshCollider>();
                    Require(existing != null && existing.sharedMesh == mesh && existing.convex && existing.enabled &&
                        !existing.isTrigger && current.localPosition == Vector3.zero &&
                        current.localRotation == Quaternion.identity && current.localScale == Vector3.one,
                        "Custom collider on " + label);
                    continue;
                }

                Require(arc.GetComponent<Collider>() == null, "Custom collider on " + label);
                var part = new GameObject("Collision");
                part.layer = player.layer;
                if (part.scene != player.scene)
                {
                    SceneManager.MoveGameObjectToScene(part, player.scene);
                }

                Undo.RegisterCreatedObjectUndo(part, Action);
                Undo.SetTransformParent(part.transform, arc, Action);
                Undo.RegisterCompleteObjectUndo(part.transform, Action);
                part.transform.localPosition = Vector3.zero;
                part.transform.localRotation = Quaternion.identity;
                part.transform.localScale = Vector3.one;
                var collider = Undo.AddComponent<MeshCollider>(part);
                Undo.RegisterCompleteObjectUndo(collider, Action);
                collider.convex = true;
                collider.sharedMaterial = sphere.sharedMaterial;
                collider.sharedMesh = mesh;
                changed = true;
            }

            Vector3 position = root.TransformPoint(face);
            if (muzzle.parent != emitter || Vector3.Distance(position, muzzle.position) > 0.0001f)
            {
                if (muzzle.parent != emitter)
                {
                    Undo.SetTransformParent(muzzle, emitter, Action);
                }

                Undo.RegisterCompleteObjectUndo(muzzle, Action);
                muzzle.SetPositionAndRotation(position, Quaternion.LookRotation(root.right, root.up));
                changed = true;
            }

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(player.scene);
            }
        }

        private static void RedirectMotion(PlayerMovementMotor motor, PlayerLandingFeedback landing, Transform armor)
        {
            // Compress the shell in player space. Only the armor rolls inside it.
            using (var serialized = new SerializedObject(motor))
            {
                serialized.FindProperty("visualShell").objectReferenceValue = armor;
                serialized.ApplyModifiedProperties();
            }

            using (var serialized = new SerializedObject(landing))
            {
                var min = serialized.FindProperty("minimumSquash");
                var max = serialized.FindProperty("maximumSquash");
                if (Mathf.Approximately(min.floatValue, 0.03f) && Mathf.Approximately(max.floatValue, 0.18f))
                {
                    min.floatValue = 0.005f;
                    max.floatValue = 0.01f;
                    serialized.ApplyModifiedProperties();
                }
            }
        }

        private static bool IsBuiltinSphere(Mesh mesh)
        {
            // The authored primitive has the Unity built-in resource GUID and local ID 10207.
            return AssetDatabase.TryGetGUIDAndLocalFileIdentifier(mesh, out string guid, out long id) &&
                guid == "0000000000000000e000000000000000" && id == 10207;
        }

        private static void CheckModel(GameObject model)
        {
            Require(model.GetComponentsInChildren<Collider>(true).Length == 0 &&
                model.GetComponentsInChildren<Rigidbody>(true).Length == 0 &&
                model.GetComponentsInChildren<MeshRenderer>(true).All(r =>
                    r.sharedMaterials.Length > 0 && r.sharedMaterials.All(m => m != null)),
                "Check physics and materials in " + model.name);
        }

        private static Transform Copy(GameObject model, Transform parent, string label)
        {
            GameObject copy = Object.Instantiate(model, parent, false);
            copy.name = label;
            Undo.RegisterCreatedObjectUndo(copy, Action);
            return copy.transform;
        }

        private static void Mount(Transform root, Transform arc, string label, int degrees)
        {
            Vector3 direction = Quaternion.AngleAxis(-degrees, Vector3.up) * Vector3.right;
            Vector3 offset = direction * 0.69f;
            if (Math.Abs(degrees) == 90)
            {
                offset.y = -0.145f;
            }

            var mount = new GameObject(label + " Mount");
            if (mount.scene != root.gameObject.scene)
            {
                SceneManager.MoveGameObjectToScene(mount, root.gameObject.scene);
            }

            mount.transform.SetPositionAndRotation(root.TransformPoint(offset),
                root.rotation * Quaternion.LookRotation(direction, Vector3.up));
            Undo.RegisterCreatedObjectUndo(mount, Action);
            Undo.SetTransformParent(mount.transform, arc, Action);
        }

        private static Vector3 Center(Transform root, Transform part)
        {
            Bounds bounds = part.GetComponent<MeshFilter>().sharedMesh.bounds;
            return root.InverseTransformPoint(part.TransformPoint(bounds.center));
        }

        private static MeshRenderer Part(Transform parent, string label)
        {
            Transform child = parent.Find(label);
            Require(child != null && child.GetComponent<MeshFilter>() != null &&
                child.GetComponent<MeshRenderer>() != null, "Missing model part " + label);
            return child.GetComponent<MeshRenderer>();
        }

        private static Object Reference(Component component, string field)
        {
            using (var serialized = new SerializedObject(component))
            {
                return serialized.FindProperty(field)?.objectReferenceValue;
            }
        }

        private static T Asset<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Require(asset != null, "Missing asset " + path);
            return asset;
        }

        private static void Require(bool valid, string message)
        {
            if (!valid)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
