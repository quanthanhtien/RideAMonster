using UnityEngine;

namespace RideADino
{
    /// <summary>Lightweight pooled-free particle helpers (kept small for mobile, GDD 6.3/15.2).</summary>
    public static class FxFactory
    {
        static Material GlowMat => GameManager.I && GameManager.I.runtimeAssets ? GameManager.I.runtimeAssets.glowMaterial : null;

        static ParticleSystem Make(string name, Transform parent, Vector3 pos)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = Layers.IgnoreRaycast;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (GlowMat) r.sharedMaterial = GlowMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        /// <summary>Velocity over lifetime with every axis in the same (two-constants) mode: Unity rejects mixed modes.</summary>
        static void Vel(ParticleSystem.VelocityOverLifetimeModule v, float yMin, float yMax, float orbitY)
        {
            v.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            v.y = new ParticleSystem.MinMaxCurve(yMin, yMax);
            v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            v.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            v.orbitalY = new ParticleSystem.MinMaxCurve(orbitY, orbitY);
            v.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        static Material dustMat;
        static Material DustMat
        {
            get
            {
                if (dustMat) return dustMat;
                const int N = 64;
                var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);   // soft round puff
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                t.Apply();
                dustMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = t, name = "DustPuff" };
                return dustMat;
            }
        }

        public static void Poof(Vector3 pos, Color color, int count = 26)
        {
            var ps = Make("Poof", null, pos);
            var main = ps.main;
            main.duration = 0.5f; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
            main.startColor = color;
            main.gravityModifier = 0.4f;
            main.maxParticles = count;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0, count) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.6f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            col.color = g;
            ps.Play();
        }

        public static ParticleSystem AttachGlow(Transform parent, Color color, float radius, int maxParticles = 14)
        {
            var ps = Make("VariantGlow", parent, parent.position + Vector3.up * radius * 0.5f);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 1.2f;
            main.startSpeed = 0.6f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            var em = ps.emission; em.rateOverTime = maxParticles / 1.2f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = Mathf.Max(0.5f, radius);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.y = 1f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(0, 1) });
            col.color = g;
            ps.Play();
            return ps;
        }

        /// <summary>
        /// Dust kicked up under a running monster (like the original's sandy puffs): world-space puffs emitted by distance
        /// travelled, so it only shows while moving. Size scales with the monster.
        /// </summary>
        public static ParticleSystem AttachDust(Transform parent, float length, float width)
        {
            float q = QualitySettings.GetQualityLevel() == 0 ? 0.5f : 1f;
            var ps = Make("Dust", parent, parent.position + Vector3.up * 0.2f - parent.forward * length * 0.25f);
            var m = ps.main;
            m.loop = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.0f);
            float s = Mathf.Clamp(length * 0.55f, 2.2f, 7f);   // big soft puffs like the reference
            m.startSize = new ParticleSystem.MinMaxCurve(s * 0.6f, s * 1.2f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.86f, 0.76f, 0.55f, 1f), new Color(0.95f, 0.88f, 0.7f, 1f));
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.gravityModifier = -0.05f;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = Mathf.RoundToInt(80 * q);
            var em = ps.emission; em.rateOverTime = 0f; em.rateOverDistance = 3.2f * q;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(Mathf.Max(0.5f, width * 0.6f), 0.1f, Mathf.Max(0.5f, length * 0.3f));
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.5f), new Keyframe(1, 1.6f)));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1f, 0), new GradientAlphaKey(0.85f, 0.45f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = DustMat;   // alpha-blended soft puff (the glow material is additive and vanishes on bright grass)
            r.sortingFudge = 10f;
            ps.Play();
            return ps;
        }

        /// <summary>
        /// Aura VFX around the player, in the aura's colour and stronger for higher tiers (like the original's auras):
        /// rising flames around the body, a spinning glow ring at the feet, sparkles drifting up, and from Golden
        /// upwards an extra soft outer flame. Counts are halved on the lowest quality level.
        /// </summary>
        public static ParticleSystem CreateAura(Transform parent, AuraConfigSO aura)
        {
            float q = QualitySettings.GetQualityLevel() == 0 ? 0.5f : 1f;

            // Authored prefab (Resources/VFX/Auras/<auraId>, MasterMagicFX style, built in the VFX project) wins;
            // the procedural 4-layer aura below stays as the fallback when no prefab exists.
            var prefab = Resources.Load<GameObject>("VFX/Auras/" + aura.auraId);
            if (prefab)
            {
                var go = Object.Instantiate(prefab, parent);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                foreach (var tr in go.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = Layers.IgnoreRaycast;
                if (q < 1f)   // lowest quality: half of every rate and cap (spec "Mobile")
                    foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        var e = ps.emission; e.rateOverTimeMultiplier *= q;
                        var mm = ps.main; mm.maxParticles = Mathf.Max(1, Mathf.RoundToInt(mm.maxParticles * q));
                    }
                var root = go.GetComponent<ParticleSystem>();
                root.Play(true);
                return root;
            }

            float t = Mathf.Clamp01((aura.staminaMultiplier - 1.5f) / 2.5f);   // 0 = Silver .. 1 = Divine
            float r = aura.radius;
            Color c = aura.color, bright = Color.Lerp(c, Color.white, 0.55f);

            Gradient Fade(Color a, Color b, float peak)
            {
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(a, 0), new GradientColorKey(b, 1) },
                          new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(peak, 0.2f), new GradientAlphaKey(peak * 0.6f, 0.6f), new GradientAlphaKey(0, 1) });
                return g;
            }

            // 1) flames rising around the body
            var flames = Make("Aura", parent, parent.position + Vector3.up * 0.1f);
            var m = flames.main;
            m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.0f);
            m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.35f * r, (0.6f + 0.3f * t) * r);
            m.startColor = c; m.simulationSpace = ParticleSystemSimulationSpace.Local;
            m.maxParticles = Mathf.RoundToInt((40 + 70 * t) * q);
            var em = flames.emission; em.rateOverTime = (28 + 60 * t) * q;
            var sh = flames.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.5f * r; sh.radiusThickness = 0.35f; sh.rotation = new Vector3(90, 0, 0);
            var vel = flames.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
            Vel(vel, 1.4f, 2.4f + 0.8f * t, 1.2f + t);
            var sz = flames.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.4f), new Keyframe(0.35f, 1f), new Keyframe(1, 0.1f)));
            var col = flames.colorOverLifetime; col.enabled = true; col.color = Fade(bright, c, 0.9f);
            var fr = flames.GetComponent<ParticleSystemRenderer>();
            fr.renderMode = ParticleSystemRenderMode.Stretch; fr.velocityScale = 0.18f; fr.lengthScale = 1.4f;
            var noise = flames.noise; noise.enabled = true; noise.strength = 0.35f; noise.frequency = 1.5f;

            // 2) glow ring at the feet
            var ring = Make("AuraRing", flames.transform, parent.position + Vector3.up * 0.08f);
            var rm = ring.main;
            rm.loop = true; rm.startLifetime = 0.7f; rm.startSpeed = 0f; rm.startSize = new ParticleSystem.MinMaxCurve(0.18f * r, 0.32f * r);
            rm.startColor = bright; rm.simulationSpace = ParticleSystemSimulationSpace.Local; rm.maxParticles = Mathf.RoundToInt(80 * q);
            var rem = ring.emission; rem.rateOverTime = (50 + 30 * t) * q;
            var rsh = ring.shape; rsh.shapeType = ParticleSystemShapeType.Circle; rsh.radius = 0.85f * r; rsh.radiusThickness = 0f; rsh.rotation = new Vector3(90, 0, 0);
            var rvel = ring.velocityOverLifetime; rvel.enabled = true; Vel(rvel, 0.15f, 0.15f, 3f);
            var rcol = ring.colorOverLifetime; rcol.enabled = true; rcol.color = Fade(Color.white, c, 0.8f);

            // 3) sparkles drifting up
            var spark = Make("AuraSparks", flames.transform, parent.position + Vector3.up * 1.0f);
            var sm = spark.main;
            sm.loop = true; sm.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f); sm.startSpeed = 0.2f;
            sm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f); sm.startColor = Color.Lerp(Color.white, c, 0.3f);
            sm.simulationSpace = ParticleSystemSimulationSpace.Local; sm.maxParticles = Mathf.RoundToInt((16 + 30 * t) * q);
            var sem = spark.emission; sem.rateOverTime = (8 + 22 * t) * q;
            var ssh = spark.shape; ssh.shapeType = ParticleSystemShapeType.Sphere; ssh.radius = 0.9f * r;
            var svel = spark.velocityOverLifetime; svel.enabled = true; Vel(svel, 0.6f, 1.3f, 0f);
            var scol = spark.colorOverLifetime; scol.enabled = true; scol.color = Fade(Color.white, bright, 1f);

            // 4) Golden and above: a big soft outer flame
            if (t >= 0.55f)
            {
                var outer = Make("AuraOuter", flames.transform, parent.position + Vector3.up * 0.2f);
                var om = outer.main;
                om.loop = true; om.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.2f); om.startSpeed = 0f;
                om.startSize = new ParticleSystem.MinMaxCurve(0.9f * r, 1.4f * r); om.startColor = new Color(c.r, c.g, c.b, 0.35f);
                om.simulationSpace = ParticleSystemSimulationSpace.Local; om.maxParticles = Mathf.RoundToInt(24 * q);
                var oem = outer.emission; oem.rateOverTime = 14 * q;
                var osh = outer.shape; osh.shapeType = ParticleSystemShapeType.Circle; osh.radius = 0.6f * r; osh.rotation = new Vector3(90, 0, 0);
                var ovel = outer.velocityOverLifetime; ovel.enabled = true; Vel(ovel, 1.0f, 1.8f, 0f);
                var ocol = outer.colorOverLifetime; ocol.enabled = true; ocol.color = Fade(c, c, 0.45f);
                outer.Play();
            }
            ring.Play(); spark.Play(); flames.Play();
            return flames;
        }
    }
}
