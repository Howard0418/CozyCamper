using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyCamper
{
    public static class CozyVisuals
    {
        private static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, GameObject> PrefabCache = new Dictionary<string, GameObject>();
        private static readonly Stack<CozyParticle> ParticlePool = new Stack<CozyParticle>();
        private static Shader _litShader;
        private static Shader _unlitShader;
        private static Mesh _cubeMesh;
        private static Mesh _coneMesh;
        private static Mesh _rockMesh;
        private static Mesh _tentMesh;
        private static Font _uiFont;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearCache()
        {
            MatCache.Clear();
            PrefabCache.Clear();
            ParticlePool.Clear();
            _litShader = null;
            _unlitShader = null;
            _cubeMesh = null;
            _coneMesh = null;
            _rockMesh = null;
            _tentMesh = null;
        }

        public static Font GetUIFont()
        {
            if (_uiFont != null) return _uiFont;
            try
            {
                _uiFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft JhengHei", "Microsoft JhengHei UI", "PingFang TC", "Noto Sans TC", "Segoe UI", "Arial" },
                    24);
            }
            catch { _uiFont = null; }

            if (_uiFont == null) _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_uiFont == null) _uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return _uiFont;
        }

        public static Material GetMat(string key, Color color, float smoothness = 0.25f, float metallic = 0f, Color emission = default, float emissionIntensity = 0f)
        {
            if (MatCache.TryGetValue(key, out var cached) && cached != null) return cached;

            if (_litShader == null)
            {
                bool isURP = GraphicsSettings.currentRenderPipeline != null;
                if (isURP) _litShader = Shader.Find("Universal Render Pipeline/Lit");
                if (_litShader == null) _litShader = Shader.Find("Standard");
                if (_litShader == null) _litShader = Shader.Find("Sprites/Default");
            }

            var mat = new Material(_litShader) { name = $"CozyMat_{key}" };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            if (emissionIntensity > 0.01f && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission * emissionIntensity);
            }

            MatCache[key] = mat;
            return mat;
        }

        public static Material GetPbrMat(string catalogKey, Color tintColor, float fallbackSmoothness = 0.25f, float fallbackMetallic = 0f, float bumpScale = 0.85f)
        {
            string cacheKey = $"pbr_{catalogKey}_{Mathf.RoundToInt(tintColor.r * 255)}_{Mathf.RoundToInt(tintColor.g * 255)}_{Mathf.RoundToInt(tintColor.b * 255)}";
            if (MatCache.TryGetValue(cacheKey, out var cached) && cached != null) return cached;

            var mat = GetMat(cacheKey, tintColor, fallbackSmoothness, fallbackMetallic);
            if (CozyAssetCatalog.TryGetPbrMaterialEntry(catalogKey, out var entry))
            {
                Texture2D albedo = !string.IsNullOrEmpty(entry.albedoPath) ? Resources.Load<Texture2D>(entry.albedoPath) : null;
                Texture2D normal = !string.IsNullOrEmpty(entry.normalPath) ? Resources.Load<Texture2D>(entry.normalPath) : null;
                Vector2 tile = new Vector2(entry.tiling, entry.tiling);

                if (albedo != null && mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", albedo);
                    mat.SetTextureScale("_BaseMap", tile);
                }
                if (normal != null && mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", normal);
                    mat.SetTextureScale("_BumpMap", tile);
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bumpScale);
                    mat.EnableKeyword("_NORMALMAP");
                }
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", entry.smoothness);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", entry.metallic);
            }
            return mat;
        }

        public static Material GetGlassMat(string key, Color color, float smoothness = 0.92f)
        {
            if (MatCache.TryGetValue(key, out var cached) && cached != null) return cached;

            if (_litShader == null)
            {
                bool isURP = GraphicsSettings.currentRenderPipeline != null;
                if (isURP) _litShader = Shader.Find("Universal Render Pipeline/Lit");
                if (_litShader == null) _litShader = Shader.Find("Standard");
            }

            var mat = new Material(_litShader) { name = $"CozyGlass_{key}" };
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f); // Transparent in URP
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.12f);

            MatCache[key] = mat;
            return mat;
        }

        public static GameObject InstantiateCC0Model(
            string resourcePath,
            string name,
            Transform parent,
            Vector3 localPos,
            Vector3 localEuler,
            Vector3 localScale,
            bool removeColliders = true,
            bool castShadows = true)
        {
            if (!PrefabCache.TryGetValue(resourcePath, out var prefab) || prefab == null)
            {
                prefab = Resources.Load<GameObject>(resourcePath);
                PrefabCache[resourcePath] = prefab;
            }
            if (prefab == null) return null;

            var inst = Object.Instantiate(prefab, parent, false);
            inst.name = name;
            inst.transform.localPosition = localPos;
            inst.transform.localEulerAngles = localEuler;
            inst.transform.localScale = localScale;

            if (removeColliders)
            {
                foreach (var c in inst.GetComponentsInChildren<Collider>(true))
                    Object.Destroy(c);
            }

            UpgradeMaterialsToURP(inst, castShadows);
            if (resourcePath.StartsWith("Realistic/Models/"))
            {
                int slash = resourcePath.LastIndexOf('/');
                if (slash > 0) ApplyExternalFolderTextures(inst, resourcePath.Substring(0, slash) + "/textures");
            }
            return inst;
        }

        private static void ApplyExternalFolderTextures(GameObject root, string texturesResFolder)
        {
            var textures = Resources.LoadAll<Texture2D>(texturesResFolder);
            if (textures == null || textures.Length == 0) return;

            Texture2D diff = null;
            Texture2D norm = null;
            for (int i = 0; i < textures.Length; i++)
            {
                string n = textures[i].name.ToLowerInvariant();
                if (n.Contains("diff") || n.Contains("albedo")) diff = textures[i];
                else if (n.Contains("nor")) norm = textures[i];
            }
            if (diff == null) return;

            string key = $"ph_mat_{texturesResFolder}";
            var mat = GetMat(key, Color.white, 0.28f, 0.05f);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", diff);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", diff);
            if (norm != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", norm);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.75f);
                mat.EnableKeyword("_NORMALMAP");
            }

            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var mats = new Material[renderers[i].sharedMaterials.Length];
                for (int m = 0; m < mats.Length; m++) mats[m] = mat;
                renderers[i].sharedMaterials = mats;
            }
        }

        public static void UpgradeMaterialsToURP(GameObject root, bool castShadows = true)
        {
            if (root == null) return;
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = true;

                var mats = r.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    var src = mats[m];
                    if (src == null) continue;
                    // Convert non-URP FBX materials to cached URP Lit with semantic PBR normal maps (wood/rock/foliage/metal)
                    if (src.shader == null || !src.shader.name.Contains("Universal Render Pipeline"))
                    {
                        Color col = Color.white;
                        if (src.HasProperty("_BaseColor")) col = src.GetColor("_BaseColor");
                        else if (src.HasProperty("_Color")) col = src.GetColor("_Color");
                        mats[m] = GetSemanticPbrMat(col, src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : null);
                        changed = true;
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        private static Material GetSemanticPbrMat(Color col, Texture mainTex)
        {
            string key = $"cc0_pbr_{Mathf.RoundToInt(col.r * 255)}_{Mathf.RoundToInt(col.g * 255)}_{Mathf.RoundToInt(col.b * 255)}";
            if (MatCache.TryGetValue(key, out var cached) && cached != null) return cached;

            // Classify surface by color signature to attach realistic Poly Haven normal relief & PBR metallic/smoothness
            float maxC = Mathf.Max(col.r, Mathf.Max(col.g, col.b));
            float minC = Mathf.Min(col.r, Mathf.Min(col.g, col.b));
            float sat = maxC > 0.001f ? (maxC - minC) / maxC : 0f;

            string normalPath = null;
            float bump = 0.45f;
            float smooth = 0.24f;
            float metal = 0f;
            float tile = 2.5f;

            if (col.g > col.r * 1.08f && col.g > col.b * 1.08f)
            {
                // Foliage / pine / moss — tone down cartoon neon greens into realistic Pacific-Northwest forest hues
                Color.RGBToHSV(col, out float h, out float s, out float v);
                // Shift minty cyan-greens toward authentic spruce/olive green and tame saturation
                h = Mathf.Lerp(h, 0.29f, 0.45f);
                s = Mathf.Min(s, 0.46f);
                v = Mathf.Clamp(v * 0.72f, 0.16f, 0.48f);
                col = Color.HSVToRGB(h, s, v);

                normalPath = "Realistic/Textures/grass_normal";
                bump = 0.48f;
                smooth = 0.14f;
                tile = 3.2f;
            }
            else if (col.r > col.g && col.g > col.b && sat > 0.18f && maxC < 0.85f)
            {
                // Warm wood / bark / furniture timber — richer natural timber tone
                col = Color.Lerp(col, new Color(0.42f, 0.28f, 0.17f), 0.25f);
                normalPath = "Realistic/Textures/oak_normal";
                bump = 0.52f;
                smooth = 0.28f;
                tile = 2.2f;
            }
            else if (sat < 0.12f && maxC > 0.68f)
            {
                // Brushed metal / appliance / ceramic
                smooth = 0.68f;
                metal = 0.45f;
            }
            else if (sat < 0.15f && maxC >= 0.25f)
            {
                // Natural stone / rock
                normalPath = "Realistic/Textures/rock_normal";
                bump = 0.68f;
                smooth = 0.16f;
                tile = 2.0f;
            }

            var mat = GetMat(key, col, smooth, metal);
            if (mainTex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);

            if (!string.IsNullOrEmpty(normalPath) && mat.HasProperty("_BumpMap"))
            {
                var nTex = Resources.Load<Texture2D>(normalPath);
                if (nTex != null)
                {
                    mat.SetTexture("_BumpMap", nTex);
                    mat.SetTextureScale("_BumpMap", new Vector2(tile, tile));
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bump);
                    mat.EnableKeyword("_NORMALMAP");
                }
            }
            return mat;
        }

        public static void AttachDistanceLOD(GameObject go, float cullRelativeHeight = 0.025f)
        {
            if (go == null) return;
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            var lod = go.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(cullRelativeHeight, renderers) });
            lod.RecalculateBounds();
        }

        public static void FitModelToBounds(GameObject inst, Vector3 targetBottomCenterLocal, float maxXZ, float maxY)
        {
            if (inst == null) return;
            var filters = inst.GetComponentsInChildren<MeshFilter>(true);
            bool hasBounds = false;
            Bounds localBounds = default;
            Matrix4x4 rootInv = inst.transform.worldToLocalMatrix;
            for (int i = 0; i < filters.Length; i++)
            {
                var mesh = filters[i].sharedMesh;
                if (mesh == null) continue;
                Matrix4x4 toRoot = rootInv * filters[i].transform.localToWorldMatrix;
                Bounds mb = mesh.bounds;
                Vector3 c = mb.center;
                Vector3 e = mb.extents;
                for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 pt = toRoot.MultiplyPoint3x4(c + new Vector3(e.x * sx, e.y * sy, e.z * sz));
                    if (!hasBounds) { localBounds = new Bounds(pt, Vector3.zero); hasBounds = true; }
                    else localBounds.Encapsulate(pt);
                }
            }
            if (!hasBounds) return;
            Vector3 size = localBounds.size;
            float scale = Mathf.Min(maxXZ / Mathf.Max(0.01f, Mathf.Max(size.x, size.z)), maxY / Mathf.Max(0.01f, size.y));
            inst.transform.localScale = Vector3.one * scale;
            Vector3 bottomCenter = new Vector3(localBounds.center.x, localBounds.min.y, localBounds.center.z);
            inst.transform.localPosition = targetBottomCenterLocal - (inst.transform.localRotation * (bottomCenter * scale));
        }

        public static Texture2D CreateSoftCircleTexture(int size = 32)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a *= a;
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        public static Material GetGhostMat(string key, Color color)
        {
            if (MatCache.TryGetValue(key, out var cached) && cached != null) return cached;

            if (_unlitShader == null)
            {
                bool isURP = GraphicsSettings.currentRenderPipeline != null;
                if (isURP) _unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
                if (_unlitShader == null) _unlitShader = Shader.Find("Sprites/Default");
            }

            var mat = new Material(_unlitShader) { name = $"Ghost_{key}" };
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f); // Transparent in URP
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = 3000;
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);

            MatCache[key] = mat;
            return mat;
        }

        public static GameObject CreatePart(
            PrimitiveType type,
            string name,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Material mat,
            Vector3 localEuler = default,
            bool removeCollider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            go.transform.localScale = localScale;

            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;

            if (removeCollider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.Destroy(c);
            }
            return go;
        }

        public static GameObject CreateCustomMesh(string name, Mesh mesh, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, Vector3 localEuler = default, bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go;
        }

        public static Mesh GetConeMesh()
        {
            if (_coneMesh != null) return _coneMesh;
            const int segs = 9;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            Vector3 tip = new Vector3(0f, 1f, 0f);
            Vector3 bottomCenter = Vector3.zero;

            for (int i = 0; i < segs; i++)
            {
                float a0 = i * Mathf.PI * 2f / segs;
                float a1 = (i + 1) * Mathf.PI * 2f / segs;
                Vector3 v0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0f, Mathf.Sin(a0) * 0.5f);
                Vector3 v1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0f, Mathf.Sin(a1) * 0.5f);

                // Flat-shaded side triangle
                int idx = verts.Count;
                verts.Add(tip);
                verts.Add(v1);
                verts.Add(v0);
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);

                // Bottom cap
                int bIdx = verts.Count;
                verts.Add(bottomCenter);
                verts.Add(v0);
                verts.Add(v1);
                tris.Add(bIdx); tris.Add(bIdx + 1); tris.Add(bIdx + 2);
            }

            _coneMesh = new Mesh { name = "StylizedCone" };
            _coneMesh.SetVertices(verts);
            _coneMesh.SetTriangles(tris, 0);
            _coneMesh.RecalculateNormals();
            _coneMesh.RecalculateBounds();
            return _coneMesh;
        }

        public static Mesh GetFacetedRockMesh()
        {
            if (_rockMesh != null) return _rockMesh;
            // Stylized faceted low-poly boulder
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var src = tmp.GetComponent<MeshFilter>().sharedMesh;
            var srcVerts = src.vertices;
            var srcTris = src.triangles;
            Object.Destroy(tmp);

            var flatVerts = new Vector3[srcTris.Length];
            var flatTris = new int[srcTris.Length];
            for (int i = 0; i < srcTris.Length; i++)
            {
                Vector3 v = srcVerts[srcTris[i]];
                float n = Mathf.PerlinNoise(v.x * 2.4f + 3.1f, v.z * 2.4f + v.y * 1.7f + 7.3f);
                v *= 0.78f + n * 0.42f;
                if (v.y < -0.15f) v.y *= 0.55f; // flatter bottom
                flatVerts[i] = v;
                flatTris[i] = i;
            }

            _rockMesh = new Mesh { name = "FacetedRock" };
            _rockMesh.vertices = flatVerts;
            _rockMesh.triangles = flatTris;
            _rockMesh.RecalculateNormals();
            _rockMesh.RecalculateBounds();
            return _rockMesh;
        }

        public static Mesh GetTentPrismMesh()
        {
            if (_tentMesh != null) return _tentMesh;
            // Clean A-frame triangular prism tent
            Vector3 fl = new Vector3(-0.42f, 0f, 0.42f);
            Vector3 fr = new Vector3(0.42f, 0f, 0.42f);
            Vector3 ft = new Vector3(0f, 0.72f, 0.42f);
            Vector3 bl = new Vector3(-0.42f, 0f, -0.42f);
            Vector3 br = new Vector3(0.42f, 0f, -0.42f);
            Vector3 bt = new Vector3(0f, 0.72f, -0.42f);

            var verts = new Vector3[]
            {
                // Front & Back gables
                fl, ft, fr,
                br, bt, bl,
                // Left slope
                bl, bt, ft,  bl, ft, fl,
                // Right slope
                fr, ft, bt,  fr, bt, br,
                // Bottom
                bl, fl, fr,  bl, fr, br
            };
            var tris = new int[verts.Length];
            for (int i = 0; i < tris.Length; i++) tris[i] = i;

            _tentMesh = new Mesh { name = "CozyTentPrism" };
            _tentMesh.vertices = verts;
            _tentMesh.triangles = tris;
            _tentMesh.RecalculateNormals();
            _tentMesh.RecalculateBounds();
            return _tentMesh;
        }

        public static void SpawnPopParticles(Vector3 pos, Color color, int count = 8, float size = 0.16f)
        {
            var mat = GetMat($"pop_{ColorUtility.ToHtmlStringRGB(color)}", color, 0.2f);
            if (_cubeMesh == null)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _cubeMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                Object.Destroy(tmp);
            }

            for (int i = 0; i < count; i++)
            {
                CozyParticle p = PopParticle();
                p.transform.position = pos + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.2f, 0.6f), Random.Range(-0.3f, 0.3f));
                p.SetMaterial(mat);
                p.gameObject.SetActive(true);
                p.Init(new Vector3(Random.Range(-2.8f, 2.8f), Random.Range(2.8f, 5.5f), Random.Range(-2.8f, 2.8f)), Random.Range(size * 0.7f, size * 1.3f), Random.Range(0.4f, 0.75f));
            }
        }

        private static CozyParticle PopParticle()
        {
            while (ParticlePool.Count > 0)
            {
                var p = ParticlePool.Pop();
                if (p != null) return p;
            }
            var go = new GameObject("CozyPop");
            go.AddComponent<MeshFilter>().sharedMesh = _cubeMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            var comp = go.AddComponent<CozyParticle>();
            comp.CacheRenderer(mr);
            return comp;
        }

        public static void ReturnParticle(CozyParticle p)
        {
            if (p == null) return;
            p.gameObject.SetActive(false);
            if (ParticlePool.Count < 96) ParticlePool.Push(p);
            else Object.Destroy(p.gameObject);
        }
    }

    public class CozyParticle : MonoBehaviour
    {
        private MeshRenderer _mr;
        private Vector3 _vel;
        private Vector3 _spin;
        private float _life;
        private float _maxLife;
        private float _baseScale;

        public void CacheRenderer(MeshRenderer mr) => _mr = mr;
        public void SetMaterial(Material mat) { if (_mr != null) _mr.sharedMaterial = mat; }

        public void Init(Vector3 vel, float scale, float life)
        {
            _vel = vel;
            _baseScale = scale;
            _life = life;
            _maxLife = life;
            _spin = new Vector3(Random.Range(-240f, 240f), Random.Range(-240f, 240f), Random.Range(-240f, 240f));
            transform.localScale = Vector3.one * scale;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _life -= dt;
            if (_life <= 0f)
            {
                CozyVisuals.ReturnParticle(this);
                return;
            }
            _vel.y -= 12f * dt;
            transform.position += _vel * dt;
            transform.Rotate(_spin * dt);
            transform.localScale = Vector3.one * (_baseScale * (_life / _maxLife));
        }
    }
}
