using UnityEngine;

namespace SphereCorridor.Corridor.Grid
{
    /// <summary>One solid kinematic press. Only the telescopic visual changes scale.</summary>
    public sealed class ClosingWallLeaf : MonoBehaviour
    {
        private ClosingWallTrap pair;
        private Rigidbody piston;
        private Transform drive;
        private readonly GameObject[] arrows = new GameObject[3];
        private Vector3 rest;
        private float travel;
        private int side;
        private int signalCount = 3;

        internal void Build(ClosingWallTrap owner, SegmentBlueprintDefinition grid,
            BoundaryTileDefinition wall, int direction)
        {
            pair = owner;
            side = direction;
            travel = grid.WidthMeters * .5f;
            float length = 2f * ClosingWallSettings.HalfLength(grid.CellSize);

            rest = new Vector3(0f, wall.Height * .5f, side * (travel + BoundaryGeometry.CoverSetback));
            transform.localPosition = rest;
            // Keep the entire swept volume solid. The rear stays behind the vehicle guide.
            var box = gameObject.AddComponent<BoxCollider>();
            float depth = travel + wall.Thickness;
            box.size = new Vector3(length, wall.Height, depth);
            box.center = Vector3.forward * (side * depth * .5f);
            var face = Instantiate(wall.SurfaceModel, transform, false).transform;
            face.localPosition = Vector3.forward * (side * wall.Thickness * .5f);
            face.localScale = new Vector3(length / 1.8f, wall.Height / 1.4f, wall.Thickness / .5f);

            drive = Instantiate(wall.InsertModel, owner.transform, false).transform;
            drive.name = name + " Drive";
            drive.localScale = new Vector3(length / 1.8f, wall.Height / 1.4f, 1f);
            drive.gameObject.SetActive(false);
            for (int i = 0; i < arrows.Length; i++)
            {
                var arrow = Instantiate(wall.LatchModel, owner.transform, false).transform;
                arrow.name = name + " Direction " + (i + 1);
                // The chevron tip points away from its pivot. Account for the imported FBX axis.
                var filter = arrow.GetComponentInChildren<MeshFilter>();
                float forward = arrow.InverseTransformPoint(
                    filter.transform.TransformPoint(filter.sharedMesh.bounds.center)).z;
                arrow.localPosition = new Vector3(0f, .036f, side * (travel - travel * (i + .32f) / arrows.Length));
                arrow.localRotation = Quaternion.Euler(0f, forward * side > 0f ? 180f : 0f, 0f);
                arrow.localScale = new Vector3(length / 1.8f, 1f, travel / 4f);
                arrows[i] = arrow.gameObject;
            }
            if (!Application.isPlaying) return;
            piston = gameObject.AddComponent<Rigidbody>();
            piston.isKinematic = true;
            piston.useGravity = false;
            piston.interpolation = RigidbodyInterpolation.Interpolate;
        }

        internal void Drive(float extension, int signals)
        {
            float stroke = extension * (travel + BoundaryGeometry.CoverSetback);
            var position = rest - Vector3.forward * (side * stroke);
            piston.MovePosition(pair.transform.TransformPoint(position));
            bool visible = stroke > .001f;
            if (drive.gameObject.activeSelf != visible) drive.gameObject.SetActive(visible);
            if (visible)
            {
                drive.localPosition = (position + rest) * .5f;
                Vector3 scale = drive.localScale;
                scale.z = stroke;
                drive.localScale = scale;
            }
            if (signals == signalCount) return;
            signalCount = signals;
            for (int i = 0; i < arrows.Length; i++) arrows[i].SetActive(i >= arrows.Length - signals);
        }

        private void OnCollisionEnter(Collision collision) =>
            pair.OnImpact(collision, -side * transform.forward);
    }
}
