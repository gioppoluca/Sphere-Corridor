using System.Collections.Generic;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Corridor.Generation;
using UnityEngine;
using UnityEngine.Rendering;

namespace SphereCorridor.Presentation
{
    /// <summary>Single flat, non-colliding stencil in local deck coordinates. X points forward.</summary>
    internal sealed class FloorMarking : MonoBehaviour
    {
        private Mesh mesh;

        internal static Transform Create(Transform parent, FloorTileDefinition tile, RoadShape curve = null, float at = 0f)
            => Build(parent, tile, null, 0, 0f, curve, at);

        internal static Transform Opening(Transform parent, BoundaryTileDefinition boundary, int side, float halfWidth)
            => Build(parent, null, boundary, side, halfWidth);

        private static Transform Build(Transform parent, FloorTileDefinition tile,
            BoundaryTileDefinition boundary, int side, float halfWidth, RoadShape curve = null, float at = 0f)
        {
            string label = boundary == null ? tile.StableId : boundary.StableId;
            var root = new GameObject("Marking " + label);
            var tr = root.transform;
            tr.SetParent(parent, false);
            tr.localPosition = Vector3.up * .024f;
            var owner = root.AddComponent<FloorMarking>();
            var vertices = new List<Vector3>(80);
            var indices = new List<int>(120);
            void Stroke(float x, float z, float u, float v, float width = .108f)
            {
                Vector3 p = new Vector3(x, 0, z), q = new Vector3(u, 0, v);
                Vector3 delta = (q - p).normalized * (.5f * width);
                Vector3 offset = new Vector3(-delta.z, 0, delta.x);
                int i = vertices.Count;
                vertices.Add(p - delta - offset); vertices.Add(p - delta + offset);
                vertices.Add(q + delta + offset); vertices.Add(q + delta - offset);
                indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
                indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
            }
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    Stroke(.84f*i,.84f*j,.54f*i,.84f*j,.065f);
                    Stroke(.84f*i,.84f*j,.84f*i,.54f*j,.065f);
                }

            Color tint;
            if (boundary != null)
            {
                if (boundary.ExposesEdge)
                {
                    tint = new Color(1f, .34f, .035f);
                    Stroke(-halfWidth + .08f, -.06f * side, halfWidth - .08f, -.06f * side, .065f);
                    for (float x = -halfWidth + .12f; x < halfWidth - .36f; x += .43f)
                        Stroke(x, -.64f * side, x + .24f, -.21f * side, .13f);
                }
                else
                {
                    tint = new Color(.15f, .8f, 1f);
                    for (int i = 0; i < 2; i++)
                    {
                        float z = -.14f - .37f * i;
                        Stroke(-.38f, z * side, 0, (z - .23f) * side);
                        Stroke(.38f, z * side, 0, (z - .23f) * side);
                    }
                }
            }
            else switch (tile.Effect)
            {
                case FloorEffect.Phase:
                    tint = new Color(.78f, .52f, 1f);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Stroke(-.48f, i * .5f, .48f, i * .5f);
                        Stroke(-.45f, i * .45f, .45f, -i * .45f);
                    }
                    break;
                case FloorEffect.Brake:
                    tint = new Color(.97f, .39f, .12f);
                    for (int i = -1; i <= 1; i++)
                        Stroke(i * .4f, -.55f, i * .4f, .55f, .16f);
                    break;
                case FloorEffect.Launcher:
                    tint = new Color(.48f, 1f, .33f);
                    Stroke(-.56f, -.52f, -.56f, .52f, .12f);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Stroke(-.28f, -.5f * i, .15f, 0f, .12f);
                        Stroke(.14f, -.5f * i, .57f, 0f, .12f);
                    }
                    break;
                case FloorEffect.Electric:
                    tint = new Color(1f,.32f,.08f);
                    Stroke(-.6f,-.2f,.08f,.23f,.16f);
                    Stroke(.08f,.23f,-.08f,-.23f,.16f);
                    Stroke(-.08f,-.23f,.6f,.2f,.16f);
                    break;
                case FloorEffect.Slippery:
                    tint = new Color(.22f,.87f,1f);
                    for (int j = -1; j <= 1; j++)
                    {
                        float z = .38f*j;
                        Stroke(-.58f,z-.12f,-.22f,z+.12f);
                        Stroke(-.22f,z+.12f,.22f,z-.12f);
                        Stroke(.22f,z-.12f,.58f,z+.12f);
                    }
                    break;
                case FloorEffect.Propulsion:
                    tint = new Color(.19f,1f,.54f);
                    for (int j = -1; j <= 1; j++)
                    {
                        float x = .42f*j;
                        Stroke(x-.15f,-.48f,x+.16f,0,.135f);
                        Stroke(x-.15f,.48f,x+.16f,0,.135f);
                    }
                    break;
                case FloorEffect.Disruptor:
                    tint = new Color(.78f,.38f,1f);
                    Stroke(-.32f,-.46f,.43f,-.46f);
                    Stroke(.43f,-.46f,.43f,.46f);
                    Stroke(.43f,.46f,-.32f,.46f);
                    Stroke(-.32f,.46f,-.57f,0);
                    Stroke(-.57f,0,-.32f,-.46f);
                    Stroke(-.63f,-.59f,.63f,.59f,.15f);
                    break;
                case FloorEffect.Fragile:
                    tint = new Color(1f,.73f,.12f);
                    Stroke(-.8f,.14f,-.33f,-.08f);
                    Stroke(-.33f,-.08f,.12f,.18f);
                    Stroke(.12f,.18f,.31f,-.18f);
                    Stroke(.31f,-.18f,.77f,-.08f);
                    Stroke(.12f,.18f,.27f,.61f);
                    Stroke(-.33f,-.08f,-.21f,-.66f);
                    break;
                default:
                    tint = new Color(1f,.18f,.4f);
                    Stroke(0,-.1f,0,.1f,.18f);
                    for (int j = -1; j <= 1; j += 2)
                        for (int i = 1; i <= 2; i++)
                        {
                            float z = .32f*i*j;
                            Stroke(-.22f*i,z-.13f*j,0,z);
                            Stroke(.22f*i,z-.13f*j,0,z);
                        }
                    break;
            }
            owner.mesh = new Mesh { name = label + " stencil" };
            if (curve != null)
                for (int i = 0; i < vertices.Count; ++i)
                    vertices[i] += Vector3.forward * (curve.Sample(at + vertices[i].x).Z - curve.Sample(at).Z);
            owner.mesh.SetVertices(vertices);
            owner.mesh.SetTriangles(indices, 0);
            owner.mesh.RecalculateNormals();
            owner.mesh.UploadMeshData(true);
            root.AddComponent<MeshFilter>().sharedMesh = owner.mesh;
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = boundary != null ? boundary.OpeningSignal : tile.Marking;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var props = new MaterialPropertyBlock();
            props.SetColor("_BaseColor", tint);
            props.SetColor("_EmissionColor", tint * 1.65f);
            renderer.SetPropertyBlock(props);
            return tr;
        }

        private void OnDestroy()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }
    }
}
