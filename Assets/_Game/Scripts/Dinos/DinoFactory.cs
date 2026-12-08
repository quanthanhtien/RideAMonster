using UnityEngine;

namespace RideADino
{
    public static class DinoFactory
    {
        static Mesh ringMesh, discMesh;
        static readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int TintId = Shader.PropertyToID("_Tint");

        /// <summary>Instantiates the species model, normalizes its size and applies variant tint.</summary>
        public static Transform CreateModel(DinosaurConfigSO cfg, DinoVariant variant, Transform parent, float lengthScale = 1f)
        {
            var go = Object.Instantiate(cfg.prefab, parent);
            go.name = cfg.displayName + "_Model";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            foreach (var cv in go.GetComponentsInChildren<Canvas>(true)) Object.Destroy(cv.gameObject);
            go.SetLayerRecursive(Layers.IgnoreRaycast);

            var anim = go.GetComponentInChildren<Animator>();
            PetAnim.SetMoving(anim, false);
            // ripped skinned meshes ship with near-zero localBounds, so frustum culling hid them on and off
            // while running (flicker): compute the real skinned bounds every frame instead
            foreach (var sm in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) sm.updateWhenOffscreen = true;

            // normalize: longest horizontal extent -> modelLength
            go.transform.localScale = Vector3.one;
            var b = go.MeshBounds();
            float extent = Mathf.Max(b.size.x, b.size.z, b.size.y, 0.01f);   // tall and long models end up the same overall size
            float s = cfg.modelLength * lengthScale / extent;
            go.transform.localScale = Vector3.one * s;
            b = go.MeshBounds();
            // feet on the ground and body centred on the root (some ripped meshes have offset pivots)
            go.transform.position += new Vector3(parent.position.x - b.center.x, parent.position.y - b.min.y, parent.position.z - b.center.z);

            Color tint = cfg.tint * VariantInfo.Tint(variant);
            if (tint != Color.white) ApplyTint(go, tint);
            ApplyMonsterLook(go);
            if (variant != DinoVariant.Normal || cfg.rarity >= Rarity.Cosmic)
                FxFactory.AttachGlow(go.transform, variant != DinoVariant.Normal ? VariantInfo.Tint(variant) : RarityInfo.Color(cfg.rarity), cfg.modelLength * lengthScale * 0.5f);
            return go.transform;
        }

        static readonly int MonsterLookId = Shader.PropertyToID("_MonsterLook");
        /// <summary>Bright toy shading on every monster mesh (keeps any tint already in the property block).</summary>
        public static void ApplyMonsterLook(GameObject go)
        {
            var block = new MaterialPropertyBlock();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r is SpriteRenderer || r is LineRenderer || r is TrailRenderer) continue;
                for (int i = 0; i < r.sharedMaterials.Length; i++)
                {
                    r.GetPropertyBlock(block, i);
                    block.SetFloat(MonsterLookId, 1f);
                    r.SetPropertyBlock(block, i);
                }
            }
        }

        public static void ApplyTint(GameObject go, Color tint)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (!m) continue;
                    mpb.Clear();
                    if (m.HasProperty(BaseColorId)) mpb.SetColor(BaseColorId, m.GetColor(BaseColorId) * tint);
                    if (m.HasProperty(ColorId)) mpb.SetColor(ColorId, m.GetColor(ColorId) * tint);
                    if (m.HasProperty(TintId)) mpb.SetColor(TintId, m.GetColor(TintId) * tint);
                    r.SetPropertyBlock(mpb, i);
                }
            }
        }

        public static GameObject CreateRing(Transform parent, float radius, out Material mat)
        {
            if (!ringMesh) ringMesh = BuildRing(0.82f, 1f, 48);
            var go = new GameObject("TargetRing");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * 0.15f;
            go.transform.localScale = Vector3.one * radius;
            go.AddComponent<MeshFilter>().sharedMesh = ringMesh;
            var mr = go.AddComponent<MeshRenderer>();
            var src = GameManager.I && GameManager.I.runtimeAssets ? GameManager.I.runtimeAssets.ringMaterial : null;
            mat = src ? new Material(src) : new Material(Shader.Find("Sprites/Default"));
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.layer = Layers.IgnoreRaycast;
            return go;
        }

        public static GameObject CreateDisc(Transform parent, float radius, Color color)
        {
            if (!discMesh) discMesh = BuildRing(0f, 1f, 40);
            var go = new GameObject("Disc");
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(90, 0, 0);
            go.transform.localScale = Vector3.one * radius;
            go.AddComponent<MeshFilter>().sharedMesh = discMesh;
            var mr = go.AddComponent<MeshRenderer>();
            var src = GameManager.I && GameManager.I.runtimeAssets ? GameManager.I.runtimeAssets.ringMaterial : null;
            var mat = src ? new Material(src) : new Material(Shader.Find("Sprites/Default"));
            mat.SetColor("_BaseColor", color);
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.layer = Layers.IgnoreRaycast;
            return go;
        }

        /// <summary>Flat ring in the XY plane (rotate 90 on X to lay on ground) with white vertex colors.</summary>
        public static Mesh BuildRing(float inner, float outer, int seg)
        {
            var m = new Mesh { name = "Ring" };
            var v = new Vector3[seg * 2];
            var c = new Color[seg * 2];
            var uv = new Vector2[seg * 2];
            var t = new int[seg * 6];
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                v[i * 2] = d * inner; v[i * 2 + 1] = d * outer;
                c[i * 2] = new Color(1, 1, 1, inner > 0 ? 0.6f : 0.9f); c[i * 2 + 1] = new Color(1, 1, 1, inner > 0 ? 1f : 0.25f);
                uv[i * 2] = new Vector2(i / (float)seg, 0); uv[i * 2 + 1] = new Vector2(i / (float)seg, 1);
                int n = (i + 1) % seg;
                t[i * 6] = i * 2; t[i * 6 + 1] = n * 2; t[i * 6 + 2] = i * 2 + 1;
                t[i * 6 + 3] = n * 2; t[i * 6 + 4] = n * 2 + 1; t[i * 6 + 5] = i * 2 + 1;
            }
            m.vertices = v; m.colors = c; m.uv = uv; m.triangles = t;
            m.RecalculateBounds();
            return m;
        }
    }
}
