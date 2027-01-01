using System.Collections.Generic;
using UnityEngine;

namespace Changbyeon
{
    /// <summary>복도에 나타나는 검은 형체의 3D 몸. 관절마다 따로 돌릴 수 있습니다.</summary>
    public class ShadowFigure : MonoBehaviour
    {
        [SerializeField] Material material;
        [SerializeField] int layer;

        Transform hips, chest, neck;
        readonly Transform[] upperArm = new Transform[2], foreArm = new Transform[2];
        readonly Transform[] thigh = new Transform[2], shin = new Transform[2];
        readonly List<Mesh> meshes = new List<Mesh>();
        System.Random random;

        void Awake()
        {
            random = new System.Random(23);
            // 다리 1.18m, 키 약 2.2m, 손끝이 무릎 아래까지 내려옵니다.
            hips = Joint("Hips", transform, new Vector3(0f, 1.18f, 0f));
            Limb(hips, new Vector3(0f, -0.08f, 0f), new Vector3(0f, 0.24f, 0f), 0.125f, 0.125f, 0.7f);
            chest = Joint("Chest", hips, new Vector3(0f, 0.16f, 0f));
            Limb(chest, Vector3.zero, new Vector3(0f, 0.3f, 0f), 0.125f, 0.175f, 0.62f);
            Limb(chest, new Vector3(0f, 0.26f, 0f), new Vector3(0f, 0.46f, 0f), 0.185f, 0.06f, 0.6f);
            neck = Joint("Neck", chest, new Vector3(0f, 0.47f, 0f));
            Limb(neck, Vector3.zero, new Vector3(0f, 0.16f, 0.02f), 0.05f, 0.045f, 1f);
            Limb(neck, new Vector3(0f, 0.11f, 0.03f), new Vector3(0f, 0.27f, 0.05f), 0.055f, 0.098f, 1f);
            Limb(neck, new Vector3(0f, 0.26f, 0.05f), new Vector3(0f, 0.39f, 0.02f), 0.099f, 0.04f, 1f);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                upperArm[i] = Joint("UpperArm", chest, new Vector3(side * 0.168f, 0.385f, 0f));
                Limb(upperArm[i], new Vector3(0f, 0.03f, 0f), new Vector3(0f, -0.46f, 0f), 0.06f, 0.04f, 1f);
                foreArm[i] = Joint("ForeArm", upperArm[i], new Vector3(0f, -0.45f, 0f));
                Limb(foreArm[i], new Vector3(0f, 0.02f, 0f), new Vector3(0f, -0.47f, 0f), 0.041f, 0.024f, 1f);
                for (int f = 0; f < 4; f++)
                {
                    float spread = (f - 1.5f) * 0.018f;
                    Limb(foreArm[i], new Vector3(spread, -0.44f, 0f),
                        new Vector3(spread * 2.4f, -0.66f - 0.02f * (f % 3), 0.03f), 0.014f, 0.005f, 1f);
                }
                thigh[i] = Joint("Thigh", hips, new Vector3(side * 0.085f, -0.02f, 0f));
                Limb(thigh[i], new Vector3(0f, 0.04f, 0f), new Vector3(0f, -0.6f, 0f), 0.088f, 0.054f, 1f);
                shin[i] = Joint("Shin", thigh[i], new Vector3(0f, -0.58f, 0f));
                Limb(shin[i], new Vector3(0f, 0.02f, 0f), new Vector3(0f, -0.56f, 0f), 0.055f, 0.032f, 1f);
                Limb(shin[i], new Vector3(0f, -0.54f, -0.03f), new Vector3(0f, -0.56f, 0.2f), 0.034f, 0.022f, 1f);
            }
            gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            foreach (var m in meshes) Destroy(m);
        }

        Transform Joint(string jointName, Transform parent, Vector3 position)
        {
            var t = new GameObject(jointName) { layer = layer }.transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            return t;
        }

        // 양 끝 굵기가 다르고 겉이 조금씩 울퉁불퉁한 관 하나.
        void Limb(Transform joint, Vector3 from, Vector3 to, float r0, float r1, float depth)
        {
            const int Rings = 14, Sides = 12;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            Vector3 axis = (to - from).normalized;
            // 양 끝을 둥글게 늘려 이웃한 관과 관절에서 이어지게 합니다.
            from -= axis * r0 * 0.8f;
            to += axis * r1 * 0.8f;
            float length = Vector3.Distance(from, to);
            Vector3 right = Vector3.Cross(axis, Mathf.Abs(axis.z) > 0.9f ? Vector3.up : Vector3.forward).normalized;
            Vector3 forward = Vector3.Cross(right, axis);
            for (int r = 0; r <= Rings; r++)
            {
                float t = 0.5f - 0.5f * Mathf.Cos(r * Mathf.PI / Rings);
                float end = Mathf.Min(t * length / r0, (1f - t) * length / r1);
                float cap = end >= 1f ? 1f : Mathf.Sqrt(Mathf.Clamp01(1f - (1f - end) * (1f - end)));
                float radius = Mathf.Lerp(r0, r1, t) * cap * (1f + ((float)random.NextDouble() - 0.5f) * 0.14f);
                Vector3 centre = Vector3.Lerp(from, to, t);
                for (int s = 0; s < Sides; s++)
                {
                    float a = s * Mathf.PI * 2f / Sides;
                    float bump = 1f + ((float)random.NextDouble() - 0.5f) * 0.12f;
                    vertices.Add(centre + (right * Mathf.Cos(a) + forward * Mathf.Sin(a) * depth) * radius * bump);
                }
            }
            for (int r = 0; r < Rings; r++)
                for (int s = 0; s < Sides; s++)
                {
                    int a = r * Sides + s, b = r * Sides + (s + 1) % Sides, c = a + Sides, d = b + Sides;
                    triangles.AddRange(new[] { a, c, b, b, c, d });
                }
            var mesh = new Mesh { name = "Limb" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            meshes.Add(mesh);
            var part = new GameObject("Mesh", typeof(MeshFilter), typeof(MeshRenderer)) { layer = layer };
            part.transform.SetParent(joint, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>몸을 숙인 채 걷는 자세. 걸음은 일부러 조금 절뚝입니다.</summary>
        public void Walk(float phase, float hunch)
        {
            float s = Mathf.Sin(phase);
            hips.localPosition = new Vector3(0f, 1.15f - 0.035f * Mathf.Abs(Mathf.Cos(phase)) - 0.02f * Mathf.Max(0f, s), 0f);
            hips.localRotation = Quaternion.Euler(4f, 6f * s, 2.5f * s);
            chest.localRotation = Quaternion.Euler(hunch, -9f * s, -2f * s);
            neck.localRotation = Quaternion.Euler(-hunch * 0.35f + 8f, 4f * s, 7f);
            for (int i = 0; i < 2; i++)
            {
                float d = i == 0 ? s : -s;
                float reach = i == 0 ? 27f : 21f;
                thigh[i].localRotation = Quaternion.Euler(-d * reach - 3f, 0f, 0f);
                shin[i].localRotation = Quaternion.Euler(10f + 30f * Mathf.Max(0f, Mathf.Cos(phase + (i == 0 ? 0f : Mathf.PI))), 0f, 0f);
                upperArm[i].localRotation = Quaternion.Euler(d * 13f - hunch * 0.7f, 0f, i == 0 ? -5f : 5f);
                foreArm[i].localRotation = Quaternion.Euler(-9f - 6f * d, 0f, 0f);
            }
        }

        /// <summary>팔을 늘어뜨리고 선 자세. tilt는 고개가 꺾인 각도입니다.</summary>
        public void Stand(float tilt, float sway)
        {
            hips.localPosition = new Vector3(0f, 1.17f, 0f);
            hips.localRotation = Quaternion.Euler(0f, 0f, 1.5f + sway);
            chest.localRotation = Quaternion.Euler(7f, 0f, -3f - sway);
            neck.localRotation = Quaternion.Euler(10f, 0f, tilt);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                thigh[i].localRotation = Quaternion.Euler(0f, 0f, side * 2f);
                shin[i].localRotation = Quaternion.Euler(3f, 0f, 0f);
                upperArm[i].localRotation = Quaternion.Euler(-5f, 0f, side * (i == 0 ? 6f : 9f));
                foreArm[i].localRotation = Quaternion.Euler(-6f, 0f, -side * 3f);
            }
        }
    }
}
