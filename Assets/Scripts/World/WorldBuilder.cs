using UnityEngine;
using UnityEngine.Rendering;

namespace CozyCamper
{
    public enum TerrainSurfaceType
    {
        Grass = 0,
        Dirt = 1,
        Asphalt = 2,
        Rock = 3,
        Water = 4
    }

    public class WorldBuilder : MonoBehaviour
    {
        public const float WorldRadius = 215f;
        private GameObject _worldRoot;
        private GameObject _skyDomeGo;
        private Material _skyMat;
        private Texture2D _skyGradTex;
        private bool _usingPanoSkyTex;
        private GameObject _sunVisual;
        private GameObject _starsRoot;
        private Transform _cloudsRoot;
        private Transform _landmarkWindmillBlades;
        private Material _cloudMat;
        private Mesh _waterMesh;
        private Vector3[] _waterBaseVerts;
        private Vector3[] _waterAnimVerts;
        private float _waterTickAccum;
        private readonly System.Collections.Generic.List<Transform> _swayTufts = new System.Collections.Generic.List<Transform>();
        private readonly System.Collections.Generic.List<float> _swayBaseYaw = new System.Collections.Generic.List<float>();
        private readonly System.Collections.Generic.List<float> _swayPhase = new System.Collections.Generic.List<float>();

        public static float SampleHeight(float x, float z)
        {
            float distFromCenter = Mathf.Sqrt(x * x + z * z);
            float centerFlat = Mathf.SmoothStep(0f, 1f, (distFromCenter - 15f) / 18f);

            float h = Mathf.Sin(x * 0.042f) * Mathf.Cos(z * 0.042f) * 2.6f
                    + Mathf.Sin((x + z) * 0.024f) * 1.5f;

            float roadDist = Mathf.Abs(distFromCenter - 36f);
            float roadFlat = Mathf.SmoothStep(0f, 1f, (roadDist - 4.5f) / 6f);

            float pondDist = Vector2.Distance(new Vector2(x, z), new Vector2(42f, 32f));
            float pondDip = pondDist < 18f ? -Mathf.SmoothStep(1f, 0f, pondDist / 18f) * 2.4f : 0f;

            // Gentle outer alpine valley rim beyond 135m for realistic 500m scenic bowl
            float outerRise = distFromCenter > 135f ? Mathf.Pow((distFromCenter - 135f) / 48f, 1.8f) * 9.5f : 0f;

            return h * centerFlat * Mathf.Lerp(0.28f, 1f, roadFlat) + pondDip + outerRise;
        }

        public static TerrainSurfaceType SampleSurfaceType(float x, float z)
        {
            float pondDist = Vector2.Distance(new Vector2(x, z), new Vector2(42f, 32f));
            if (pondDist < 14.5f) return TerrainSurfaceType.Water;
            if (pondDist < 19.5f) return TerrainSurfaceType.Dirt;

            float r = Mathf.Sqrt(x * x + z * z);
            if (Mathf.Abs(r - 36f) < 4.4f) return TerrainSurfaceType.Asphalt;
            if (r < 11.2f) return TerrainSurfaceType.Dirt;

            Vector3 n = SampleNormal(x, z);
            if (n.y < 0.89f) return TerrainSurfaceType.Rock;
            return TerrainSurfaceType.Grass;
        }

        public static Vector3 SampleNormal(float x, float z)
        {
            const float eps = 0.6f;
            float hL = SampleHeight(x - eps, z);
            float hR = SampleHeight(x + eps, z);
            float hD = SampleHeight(x, z - eps);
            float hU = SampleHeight(x, z + eps);
            return new Vector3(hL - hR, 2f * eps, hD - hU).normalized;
        }

        public void BuildWorld()
        {
            if (_worldRoot != null) Destroy(_worldRoot);
            _worldRoot = new GameObject("SunlitWorld");

            BuildSkyDomeAndClouds();
            BuildDistantMountains();
            BuildStylizedTerrain();
            BuildPondAndPier();
            BuildCampsiteClearing();
            BuildAmberRidgeLandmarkAndGates();
            PopulateNatureAndResources();
        }

        private void Update()
        {
            float t = Time.time;
            if (_cloudsRoot != null)
            {
                _cloudsRoot.Rotate(0f, 0.55f * Time.deltaTime, 0f);
            }
            if (_landmarkWindmillBlades != null)
            {
                _landmarkWindmillBlades.Rotate(0f, 0f, 42f * Time.deltaTime, Space.Self);
            }
            if (_waterMesh != null && _waterBaseVerts != null)
            {
                _waterTickAccum += Time.deltaTime;
                if (_waterTickAccum >= 0.033f)
                {
                    _waterTickAccum = 0f;
                    for (int i = 0; i < _waterBaseVerts.Length; i++)
                    {
                        Vector3 v = _waterBaseVerts[i];
                        float wave = Mathf.Sin(v.x * 0.55f + t * 1.9f) * 0.055f + Mathf.Cos(v.z * 0.48f - t * 1.5f) * 0.045f;
                        _waterAnimVerts[i] = new Vector3(v.x, v.y + wave, v.z);
                    }
                    _waterMesh.vertices = _waterAnimVerts;
                    _waterMesh.RecalculateNormals();
                }
            }
            var cam = Camera.main;
            Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;
            for (int i = 0; i < _swayTufts.Count; i++)
            {
                var tf = _swayTufts[i];
                if (tf == null) continue;
                if ((tf.position - camPos).sqrMagnitude > 4225f) continue; // 65m distance sway culling for 60 FPS
                float sway = Mathf.Sin(t * 1.85f + _swayPhase[i]) * 5.5f;
                tf.localRotation = Quaternion.Euler(sway * 0.55f, _swayBaseYaw[i], sway);
            }
        }

        private void BuildSkyDomeAndClouds()
        {
            // Inverted sky dome with vertical gradient texture
            _skyGradTex = new Texture2D(2, 64, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            bool isURP = GraphicsSettings.currentRenderPipeline != null;
            Shader unlit = isURP ? Shader.Find("Universal Render Pipeline/Unlit") : Shader.Find("Unlit/Texture");
            if (unlit == null) unlit = Shader.Find("Sprites/Default");
            _skyMat = new Material(unlit) { name = "CozySkyDomeMat" };
            var panoTex = Resources.Load<Texture2D>("Realistic/Sky/day_sky_pano");
            if (panoTex != null)
            {
                _usingPanoSkyTex = true;
                if (_skyMat.HasProperty("_BaseMap")) _skyMat.SetTexture("_BaseMap", panoTex);
                if (_skyMat.HasProperty("_MainTex")) _skyMat.SetTexture("_MainTex", panoTex);
            }
            else
            {
                if (_skyMat.HasProperty("_BaseMap")) _skyMat.SetTexture("_BaseMap", _skyGradTex);
                if (_skyMat.HasProperty("_MainTex")) _skyMat.SetTexture("_MainTex", _skyGradTex);
            }
            if (_skyMat.HasProperty("_BaseColor")) _skyMat.SetColor("_BaseColor", Color.white);
            if (_skyMat.HasProperty("_Color")) _skyMat.SetColor("_Color", Color.white);

            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "StylizedSkyDome";
            _skyDomeGo = dome;
            dome.transform.SetParent(_worldRoot.transform, false);
            dome.transform.localScale = Vector3.one * 580f;
            Destroy(dome.GetComponent<Collider>());

            // Invert triangles so we see the inside of the sky sphere
            var mf = dome.GetComponent<MeshFilter>();
            var mesh = Instantiate(mf.sharedMesh);
            var tris = mesh.triangles;
            for (int i = 0; i < tris.Length; i += 3)
            {
                int tmp = tris[i + 1];
                tris[i + 1] = tris[i + 2];
                tris[i + 2] = tmp;
            }
            mesh.triangles = tris;
            mf.sharedMesh = mesh;

            var mr = dome.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _skyMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            // Glowing stylized Sun orb
            var sunMat = CozyVisuals.GetMat("cozy_sun", new Color(1f, 0.95f, 0.78f), 0f, 0f, new Color(1f, 0.92f, 0.65f), 2.4f);
            _sunVisual = CozyVisuals.CreatePart(PrimitiveType.Sphere, "StylizedSun", _worldRoot.transform, new Vector3(110f, 95f, 120f), Vector3.one * 18f, sunMat);
            _sunVisual.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Starfield (shown during Starry Camp preset)
            _starsRoot = new GameObject("Starfield");
            _starsRoot.transform.SetParent(_worldRoot.transform, false);
            var starMat = CozyVisuals.GetMat("cozy_star", Color.white, 0f, 0f, new Color(0.92f, 0.96f, 1f), 2.2f);
            Random.InitState(777);
            for (int i = 0; i < 65; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.75f + 0.2f;
                var st = CozyVisuals.CreatePart(PrimitiveType.Sphere, $"Star_{i}", _starsRoot.transform, dir.normalized * 175f, Vector3.one * Random.Range(0.55f, 1.35f), starMat);
                st.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            _starsRoot.SetActive(false);

            // Drifting fluffy stylized clouds
            _cloudsRoot = new GameObject("FluffyClouds").transform;
            _cloudsRoot.SetParent(_worldRoot.transform, false);
            _cloudMat = CozyVisuals.GetMat("cozy_cloud", new Color(0.98f, 0.98f, 0.96f), 0.05f, 0f, new Color(0.95f, 0.94f, 0.90f), 0.25f);
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2f / 16f + Random.Range(-0.15f, 0.15f);
                float r = Random.Range(48f, 130f);
                float h = Random.Range(34f, 52f);
                var cloud = new GameObject($"Cloud_{i}").transform;
                cloud.SetParent(_cloudsRoot, false);
                cloud.localPosition = new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r);
                cloud.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                float s = Random.Range(0.9f, 1.6f);
                cloud.localScale = Vector3.one * s;

                CreateCloudPuff(cloud, Vector3.zero, new Vector3(7.5f, 3.0f, 4.2f));
                CreateCloudPuff(cloud, new Vector3(-3.0f, -0.4f, 0.5f), new Vector3(4.8f, 2.3f, 3.5f));
                CreateCloudPuff(cloud, new Vector3(3.2f, -0.3f, -0.4f), new Vector3(5.2f, 2.5f, 3.6f));
                CreateCloudPuff(cloud, new Vector3(0.4f, 1.1f, 0.2f), new Vector3(4.6f, 2.4f, 3.2f));
            }
        }

        private void CreateCloudPuff(Transform parent, Vector3 pos, Vector3 scale)
        {
            var puff = CozyVisuals.CreatePart(PrimitiveType.Sphere, "Puff", parent, pos, scale, _cloudMat);
            var r = puff.GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        public void SetSkyDomeVisible(bool visible)
        {
            if (_skyDomeGo != null) _skyDomeGo.SetActive(visible);
        }

        public void UpdateSkyTheme(Color horizonCol, Color midSkyCol, Color zenithCol, Color cloudTint, Vector3 sunPos, bool showStars)
        {
            if (_usingPanoSkyTex && _skyMat != null)
            {
                Color skyTint = showStars
                    ? new Color(0.10f, 0.14f, 0.28f)
                    : Color.Lerp(Color.white, horizonCol, 0.35f);
                if (_skyMat.HasProperty("_BaseColor")) _skyMat.SetColor("_BaseColor", skyTint);
                if (_skyMat.HasProperty("_Color")) _skyMat.SetColor("_Color", skyTint);
            }
            else if (_skyGradTex != null)
            {
                var px = new Color[2 * 64];
                for (int y = 0; y < 64; y++)
                {
                    float t = y / 63f;
                    // Bottom half (below horizon) stays warm horizon color; top half blends smoothly to zenith
                    Color c;
                    if (t < 0.48f) c = horizonCol;
                    else if (t < 0.72f) c = Color.Lerp(horizonCol, midSkyCol, (t - 0.48f) / 0.24f);
                    else c = Color.Lerp(midSkyCol, zenithCol, (t - 0.72f) / 0.28f);
                    px[y * 2] = c;
                    px[y * 2 + 1] = c;
                }
                _skyGradTex.SetPixels(px);
                _skyGradTex.Apply(false, false);
            }

            if (_cloudMat != null)
            {
                if (_cloudMat.HasProperty("_BaseColor")) _cloudMat.SetColor("_BaseColor", cloudTint);
                if (_cloudMat.HasProperty("_Color")) _cloudMat.SetColor("_Color", cloudTint);
            }

            if (_sunVisual != null)
            {
                _sunVisual.SetActive(!showStars);
                _sunVisual.transform.position = sunPos;
            }
            if (_starsRoot != null) _starsRoot.SetActive(showStars);
        }

        private void BuildDistantMountains()
        {
            var mtnRoot = new GameObject("DistantMountains").transform;
            mtnRoot.SetParent(_worldRoot.transform, false);
            var mtnNear = CozyVisuals.GetMat("mtn_near", new Color(0.42f, 0.58f, 0.52f), 0.1f);
            var mtnFar = CozyVisuals.GetMat("mtn_far", new Color(0.48f, 0.62f, 0.68f), 0.1f);
            var snowCap = CozyVisuals.GetMat("mtn_snow", new Color(0.95f, 0.96f, 0.97f), 0.15f);
            Mesh cone = CozyVisuals.GetConeMesh();

            Random.InitState(404);
            for (int i = 0; i < 30; i++)
            {
                float a = i * Mathf.PI * 2f / 30f + Random.Range(-0.08f, 0.08f);
                float r = Random.Range(255f, 305f);
                float h = Random.Range(42f, 82f);
                float w = Random.Range(58f, 96f);
                Vector3 pos = new Vector3(Mathf.Cos(a) * r, -4f, Mathf.Sin(a) * r);
                Material mat = (i % 2 == 0) ? mtnNear : mtnFar;
                CozyVisuals.CreateCustomMesh($"Mountain_{i}", cone, mtnRoot, pos, new Vector3(w, h, w), mat, new Vector3(0f, Random.Range(0f, 360f), 0f), false);

                if (h > 40f)
                {
                    CozyVisuals.CreateCustomMesh($"SnowCap_{i}", cone, mtnRoot, pos + Vector3.up * (h * 0.74f), new Vector3(w * 0.27f, h * 0.27f, w * 0.27f), snowCap, Vector3.zero, false);
                }
            }
        }

        private void BuildStylizedTerrain()
        {
            const int res = 160;
            const float size = 500f;
            float half = size * 0.5f;

            var mesh = new Mesh
            {
                name = "CozyRealisticValleyTerrain",
                indexFormat = IndexFormat.UInt32
            };
            var verts = new Vector3[(res + 1) * (res + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new int[res * res * 6];

            for (int iz = 0; iz <= res; iz++)
            {
                for (int ix = 0; ix <= res; ix++)
                {
                    int idx = iz * (res + 1) + ix;
                    float x = (ix / (float)res) * size - half;
                    float z = (iz / (float)res) * size - half;
                    verts[idx] = new Vector3(x, SampleHeight(x, z), z);
                    uvs[idx] = new Vector2(ix / (float)res, iz / (float)res);
                }
            }

            int ti = 0;
            for (int iz = 0; iz < res; iz++)
            {
                for (int ix = 0; ix < res; ix++)
                {
                    int a = iz * (res + 1) + ix;
                    int b = a + 1;
                    int c = a + (res + 1);
                    int d = c + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            // 512x512 RGBA Splatmap (R=Grass, G=Dirt/Shore, B=Asphalt Scenic Highway, A=Steep Rock)
            const int texSize = 512;
            var splatTex = new Texture2D(texSize, texSize, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color[texSize * texSize];

            for (int y = 0; y < texSize; y++)
            {
                for (int x = 0; x < texSize; x++)
                {
                    float wx = (x / (float)(texSize - 1)) * size - half;
                    float wz = (y / (float)(texSize - 1)) * size - half;
                    float r = Mathf.Sqrt(wx * wx + wz * wz);

                    float wGrass = 1f;
                    float wDirt = 0f;
                    float wAsphalt = 0f;
                    float wRock = 0f;

                    // Scenic asphalt highway ring (r = 36m) with smooth gravel/dirt shoulders
                    float roadDist = Mathf.Abs(r - 36f);
                    if (roadDist < 6.4f)
                    {
                        float asphaltBlend = 1f - Mathf.SmoothStep(3.1f, 4.4f, roadDist);
                        float shoulderBlend = (1f - Mathf.SmoothStep(4.0f, 6.4f, roadDist)) * (1f - asphaltBlend);
                        wAsphalt = asphaltBlend;
                        wDirt = Mathf.Max(wDirt, shoulderBlend * 0.85f);
                    }

                    // Campsite dirt clearing
                    if (r < 12.0f)
                    {
                        float blend = 1f - Mathf.SmoothStep(6.8f, 12.0f, r);
                        wDirt = Mathf.Max(wDirt, blend * 0.82f);
                    }

                    // Lake sandy/earthy shoreline
                    float pondDist = Vector2.Distance(new Vector2(wx, wz), new Vector2(42f, 32f));
                    if (pondDist < 20f)
                    {
                        float blend = 1f - Mathf.SmoothStep(12.5f, 20f, pondDist);
                        wDirt = Mathf.Max(wDirt, blend * 0.95f);
                    }

                    // Steep hillside & alpine rim rock exposure
                    Vector3 n = SampleNormal(wx, wz);
                    float slope = 1f - n.y;
                    if (slope > 0.06f)
                    {
                        wRock = Mathf.SmoothStep(0.06f, 0.22f, slope);
                    }

                    float nonGrass = Mathf.Clamp01(wDirt + wAsphalt + wRock);
                    wGrass = Mathf.Clamp01(1f - nonGrass);
                    px[y * texSize + x] = new Color(wGrass, wDirt, wAsphalt, wRock);
                }
            }
            splatTex.SetPixels(px);
            splatTex.Apply(true, false);

            var terrainGo = new GameObject("RealisticValleyTerrain");
            terrainGo.transform.SetParent(_worldRoot.transform, false);
            terrainGo.AddComponent<MeshFilter>().sharedMesh = mesh;
            terrainGo.AddComponent<MeshCollider>().sharedMesh = mesh;
            var mr = terrainGo.AddComponent<MeshRenderer>();

            Shader terrainShader = Shader.Find("CozyCamper/RealisticTerrainURP");
            Material mat;
            if (terrainShader != null)
            {
                mat = new Material(terrainShader) { name = "CozyRealisticTerrainMat" };
                mat.SetTexture("_SplatMap", splatTex);
                mat.SetFloat("_TileScale", 64f);
                mat.SetFloat("_BumpStrength", 0.9f);
                mat.SetFloat("_Smoothness", 0.18f);

                BindTex(mat, "_GrassAlbedo", "Realistic/Textures/grass_albedo");
                BindTex(mat, "_GrassNormal", "Realistic/Textures/grass_normal");
                BindTex(mat, "_DirtAlbedo", "Realistic/Textures/dirt_albedo");
                BindTex(mat, "_DirtNormal", "Realistic/Textures/dirt_normal");
                BindTex(mat, "_AsphaltAlbedo", "Realistic/Textures/asphalt_albedo");
                BindTex(mat, "_AsphaltNormal", "Realistic/Textures/asphalt_normal");
                BindTex(mat, "_RockAlbedo", "Realistic/Textures/rock_albedo");
                BindTex(mat, "_RockNormal", "Realistic/Textures/rock_normal");
            }
            else
            {
                mat = CozyVisuals.GetPbrMat("terrain.grass", Color.white, 0.14f, 0f, 0.7f);
            }

            mr.sharedMaterial = mat;
            mr.receiveShadows = true;
            mr.shadowCastingMode = ShadowCastingMode.Off;

            // Scenic roadside wooden guardrail posts along the asphalt highway ring
            BuildHighwayPosts();

            // 3,000 GPU-instanced realistic grass tufts rendered in 3 GPU batches
            var instancer = terrainGo.AddComponent<GrassInstancer>();
            instancer.Populate(3000, 185f);
        }

        private static void BindTex(Material mat, string prop, string resPath)
        {
            var t = Resources.Load<Texture2D>(resPath);
            if (t != null && mat.HasProperty(prop)) mat.SetTexture(prop, t);
        }

        private void BuildHighwayPosts()
        {
            var postsRoot = new GameObject("ScenicHighwayPosts").transform;
            postsRoot.SetParent(_worldRoot.transform, false);
            var woodPost = CozyVisuals.GetPbrMat("cabin.oak", new Color(0.68f, 0.56f, 0.44f), 0.22f, 0f, 0.7f);
            var reflectorMat = CozyVisuals.GetMat("hwy_reflector", new Color(1f, 0.78f, 0.22f), 0.5f, 0f, new Color(1f, 0.72f, 0.15f), 1.6f);

            const int count = 28;
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2f / count;
                float r = 41.2f; // Outer shoulder of the 36m scenic ring
                float x = Mathf.Cos(a) * r;
                float z = Mathf.Sin(a) * r;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(42f, 32f)) < 18.5f) continue;

                float y = SampleHeight(x, z);
                var p = new GameObject($"MilePost_{i}").transform;
                p.SetParent(postsRoot, false);
                p.position = new Vector3(x, y, z);
                p.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                CozyVisuals.CreatePart(PrimitiveType.Cube, "Post", p, new Vector3(0f, 0.48f, 0f), new Vector3(0.14f, 0.96f, 0.14f), woodPost);
                CozyVisuals.CreatePart(PrimitiveType.Cube, "Reflector", p, new Vector3(-0.08f, 0.76f, 0f), new Vector3(0.03f, 0.14f, 0.10f), reflectorMat);
            }
        }

        private void BuildPondAndPier()
        {
            Vector3 pondCenter = new Vector3(42f, -0.28f, 32f);
            var waterMat = CozyVisuals.GetGlassMat("sunny_water_glass", new Color(0.18f, 0.70f, 0.82f, 0.82f), 0.94f);

            // Animated subdivided circular water surface
            const int rings = 10;
            const int segs = 28;
            const float radius = 15.2f;
            var verts = new System.Collections.Generic.List<Vector3> { Vector3.zero };
            var tris = new System.Collections.Generic.List<int>();
            for (int r = 1; r <= rings; r++)
            {
                float rad = (r / (float)rings) * radius;
                for (int s = 0; s < segs; s++)
                {
                    float a = s * Mathf.PI * 2f / segs;
                    verts.Add(new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad));
                }
            }
            for (int s = 0; s < segs; s++)
            {
                int next = (s + 1) % segs;
                tris.Add(0); tris.Add(1 + next); tris.Add(1 + s);
            }
            for (int r = 1; r < rings; r++)
            {
                int innerStart = 1 + (r - 1) * segs;
                int outerStart = 1 + r * segs;
                for (int s = 0; s < segs; s++)
                {
                    int next = (s + 1) % segs;
                    int a = innerStart + s;
                    int b = innerStart + next;
                    int c = outerStart + s;
                    int d = outerStart + next;
                    tris.Add(a); tris.Add(b); tris.Add(d);
                    tris.Add(a); tris.Add(d); tris.Add(c);
                }
            }
            _waterBaseVerts = verts.ToArray();
            _waterAnimVerts = new Vector3[_waterBaseVerts.Length];
            System.Array.Copy(_waterBaseVerts, _waterAnimVerts, _waterBaseVerts.Length);
            _waterMesh = new Mesh { name = "AnimatedLakeWater" };
            _waterMesh.vertices = _waterAnimVerts;
            _waterMesh.triangles = tris.ToArray();
            _waterMesh.RecalculateNormals();

            var waterGo = CozyVisuals.CreateCustomMesh("SunnyPond", _waterMesh, _worldRoot.transform, pondCenter, Vector3.one, waterMat, Vector3.zero, false);
            waterGo.GetComponent<MeshRenderer>().receiveShadows = true;

            // Soft sunlit shoreline foam ring where water meets sand
            var foamMat = CozyVisuals.GetGhostMat("lake_foam", new Color(0.95f, 0.98f, 1f, 0.34f));
            var foamRing = CozyVisuals.CreatePart(PrimitiveType.Cylinder, "ShoreFoam", _worldRoot.transform, pondCenter + new Vector3(0f, -0.02f, 0f), new Vector3(31.2f, 0.02f, 31.2f), foamMat);
            foamRing.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Charming wooden pier jutting into the lake
            var pierRoot = new GameObject("LakesidePier").transform;
            pierRoot.SetParent(_worldRoot.transform, false);
            pierRoot.position = new Vector3(29.5f, 0.05f, 27.5f);
            pierRoot.LookAt(new Vector3(42f, 0.05f, 32f));
            var plankMat = CozyVisuals.GetPbrMat("cabin.oak", new Color(0.90f, 0.78f, 0.64f), 0.24f, 0f, 0.8f);
            var postMat = CozyVisuals.GetMat("pier_post", new Color(0.45f, 0.30f, 0.18f), 0.15f);
            for (int i = 0; i < 8; i++)
            {
                CozyVisuals.CreatePart(PrimitiveType.Cube, $"Plank_{i}", pierRoot, new Vector3(0f, 0.12f, i * 0.72f), new Vector3(2.4f, 0.12f, 0.62f), plankMat);
            }
            for (int i = 0; i < 4; i++)
            {
                float z = i * 1.8f;
                CozyVisuals.CreatePart(PrimitiveType.Cylinder, $"PostL_{i}", pierRoot, new Vector3(-1.05f, -0.25f, z), new Vector3(0.22f, 0.9f, 0.22f), postMat);
                CozyVisuals.CreatePart(PrimitiveType.Cylinder, $"PostR_{i}", pierRoot, new Vector3(1.05f, -0.25f, z), new Vector3(0.22f, 0.9f, 0.22f), postMat);
            }

            // Shoreline CC0 boulders & floating lily pads
            var lilyMat = CozyVisuals.GetMat("lily_pad", new Color(0.28f, 0.66f, 0.30f), 0.25f);
            var lotusMat = CozyVisuals.GetMat("lotus_pink", new Color(0.98f, 0.65f, 0.76f), 0.3f);
            string[] rockPaths = { "Models/Nature/rock_largeA", "Models/Nature/rock_smallA", "Models/Nature/rock_tallA" };

            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2f / 16f;
                float r = Random.Range(13.8f, 16.0f);
                Vector3 rp = new Vector3(42f + Mathf.Cos(a) * r, -0.35f, 32f + Mathf.Sin(a) * r);
                float sc = Random.Range(1.4f, 2.6f);
                if (CozyVisuals.InstantiateCC0Model(rockPaths[i % rockPaths.Length], $"ShoreRock_{i}", _worldRoot.transform, rp, new Vector3(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc) == null)
                {
                    CozyVisuals.CreateCustomMesh($"ShoreRock_{i}", CozyVisuals.GetFacetedRockMesh(), _worldRoot.transform, rp, Vector3.one * sc, CozyVisuals.GetMat("shore_rock", new Color(0.54f, 0.56f, 0.58f), 0.18f));
                }
            }
            for (int i = 0; i < 12; i++)
            {
                Vector2 lp2 = Random.insideUnitCircle * 9.5f;
                Vector3 lp = new Vector3(42f + lp2.x, -0.22f, 32f + lp2.y);
                CozyVisuals.CreatePart(PrimitiveType.Cylinder, $"Lily_{i}", _worldRoot.transform, lp, new Vector3(0.85f, 0.03f, 0.85f), lilyMat);
                if (i % 3 == 0)
                {
                    CozyVisuals.CreatePart(PrimitiveType.Sphere, $"Lotus_{i}", _worldRoot.transform, lp + Vector3.up * 0.1f, Vector3.one * 0.26f, lotusMat);
                }
            }
        }

        private void BuildCampsiteClearing()
        {
            Vector3 campPos = new Vector3(7.5f, SampleHeight(7.5f, 6f), 6f);
            var campRoot = new GameObject("CozyCampfire").transform;
            campRoot.SetParent(_worldRoot.transform, false);
            campRoot.position = campPos;

            var fireMat = CozyVisuals.GetMat("camp_fire", new Color(1f, 0.62f, 0.18f), 0.2f, 0f, new Color(1f, 0.55f, 0.12f), 2.4f);
            var woodMat = CozyVisuals.GetMat("wood_bark", new Color(0.46f, 0.30f, 0.17f), 0.15f);
            var tableWood = CozyVisuals.GetMat("picnic_wood", new Color(0.78f, 0.58f, 0.36f), 0.2f);

            if (CozyVisuals.InstantiateCC0Model("Models/Nature/campfire_stones", "CampfireCC0", campRoot, Vector3.zero, Vector3.zero, Vector3.one * 1.9f) == null)
            {
                Mesh rockMesh = CozyVisuals.GetFacetedRockMesh();
                var stoneMat = CozyVisuals.GetMat("camp_stone", new Color(0.55f, 0.56f, 0.58f), 0.18f);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI * 2f / 8f;
                    CozyVisuals.CreateCustomMesh($"Stone_{i}", rockMesh, campRoot, new Vector3(Mathf.Cos(a) * 0.95f, 0.15f, Mathf.Sin(a) * 0.95f), new Vector3(0.55f, 0.38f, 0.55f), stoneMat);
                }
            }
            CozyVisuals.CreateCustomMesh("Flame", CozyVisuals.GetConeMesh(), campRoot, new Vector3(0f, 0.24f, 0f), new Vector3(0.55f, 0.85f, 0.55f), fireMat, Vector3.zero, false);
            CozyVisuals.InstantiateCC0Model("Models/Nature/tent_detailedOpen", "CampTentCC0", campRoot, new Vector3(-3.8f, 0f, -2.5f), new Vector3(0f, 42f, 0f), Vector3.one * 2.1f);
            CozyVisuals.InstantiateCC0Model("Models/Nature/log_stack", "CampLogsCC0", campRoot, new Vector3(2.2f, 0f, 2.0f), new Vector3(0f, -25f, 0f), Vector3.one * 1.4f);

            var lightGo = new GameObject("CampfireLight");
            lightGo.transform.SetParent(campRoot, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.68f, 0.32f);
            l.range = 14f;
            l.intensity = 2.8f;

            // Realistic Poly Haven CC0 wooden camp table, folding stools & barrel stove next to campfire!
            var campTbl = CozyVisuals.InstantiateCC0Model("Realistic/Models/wood_table/wood_table", "CampTablePBR", campRoot, Vector3.zero, new Vector3(0f, -28f, 0f), Vector3.one);
            if (campTbl != null)
            {
                CozyVisuals.FitModelToBounds(campTbl, new Vector3(3.1f, 0f, -1.6f), 1.8f, 0.85f);
                var stool1 = CozyVisuals.InstantiateCC0Model("Realistic/Models/camp_stool/camp_stool", "CampStool1", campRoot, Vector3.zero, new Vector3(0f, 35f, 0f), Vector3.one);
                CozyVisuals.FitModelToBounds(stool1, new Vector3(2.2f, 0f, -2.5f), 0.55f, 0.52f);
                var stool2 = CozyVisuals.InstantiateCC0Model("Realistic/Models/camp_stool/camp_stool", "CampStool2", campRoot, Vector3.zero, new Vector3(0f, -125f, 0f), Vector3.one);
                CozyVisuals.FitModelToBounds(stool2, new Vector3(3.9f, 0f, -0.8f), 0.55f, 0.52f);
                var stove = CozyVisuals.InstantiateCC0Model("Realistic/Models/camp_stove/camp_stove", "CampStovePBR", campRoot, Vector3.zero, new Vector3(0f, 15f, 0f), Vector3.one);
                CozyVisuals.FitModelToBounds(stove, new Vector3(-2.1f, 0f, -1.5f), 0.72f, 1.05f);
            }
            else
            {
                var table = new GameObject("PicnicTable").transform;
                table.SetParent(campRoot, false);
                table.localPosition = new Vector3(3.2f, 0f, -1.6f);
                table.localRotation = Quaternion.Euler(0f, -28f, 0f);
                CozyVisuals.CreatePart(PrimitiveType.Cube, "Top", table, new Vector3(0f, 0.78f, 0f), new Vector3(2.2f, 0.12f, 1.05f), tableWood);
            }

            // Wooden campsite signpost
            var sign = new GameObject("CampSignpost").transform;
            sign.SetParent(campRoot, false);
            sign.localPosition = new Vector3(-2.6f, 0f, 2.2f);
            sign.localRotation = Quaternion.Euler(0f, 35f, 0f);
            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "Post", sign, new Vector3(0f, 1.05f, 0f), new Vector3(0.16f, 1.05f, 0.16f), woodMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "Board1", sign, new Vector3(0.35f, 1.75f, 0f), new Vector3(1.1f, 0.28f, 0.08f), tableWood, new Vector3(0f, 0f, 4f));
            CozyVisuals.CreatePart(PrimitiveType.Cube, "Board2", sign, new Vector3(-0.28f, 1.38f, 0f), new Vector3(0.95f, 0.24f, 0.08f), tableWood, new Vector3(0f, 0f, -5f));
        }

        private void BuildAmberRidgeLandmarkAndGates()
        {
            // Amber Ridge iconic hilltop wooden windmill landmark at (-58, 48)
            Vector3 wmPos = new Vector3(-58f, SampleHeight(-58f, 48f), 48f);
            var wmRoot = new GameObject("AmberRidgeWindmill").transform;
            wmRoot.SetParent(_worldRoot.transform, false);
            wmRoot.position = wmPos;
            wmRoot.rotation = Quaternion.Euler(0f, 135f, 0f);

            var stoneMat = CozyVisuals.GetMat("wm_stone", new Color(0.84f, 0.78f, 0.68f), 0.16f);
            var roofMat = CozyVisuals.GetMat("wm_roof", new Color(0.82f, 0.42f, 0.24f), 0.2f);
            var bladeMat = CozyVisuals.GetMat("wm_blade", new Color(0.96f, 0.92f, 0.82f), 0.2f);

            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "Tower", wmRoot, new Vector3(0f, 3.8f, 0f), new Vector3(3.2f, 3.8f, 3.2f), stoneMat);
            CozyVisuals.CreateCustomMesh("Roof", CozyVisuals.GetConeMesh(), wmRoot, new Vector3(0f, 7.4f, 0f), new Vector3(4.0f, 2.6f, 4.0f), roofMat);
            var hub = new GameObject("WindmillHub").transform;
            hub.SetParent(wmRoot, false);
            hub.localPosition = new Vector3(0f, 6.2f, 1.75f);
            for (int i = 0; i < 4; i++)
            {
                var sail = new GameObject($"Sail_{i}").transform;
                sail.SetParent(hub, false);
                sail.localRotation = Quaternion.Euler(0f, 0f, i * 90f);
                CozyVisuals.CreatePart(PrimitiveType.Cube, "Blade", sail, new Vector3(0f, 2.2f, 0f), new Vector3(0.75f, 4.2f, 0.1f), bladeMat);
            }
            _landmarkWindmillBlades = hub;

            // Spawn unlockable wooden region gates
            Vector3 lakeGatePos = new Vector3(20f, SampleHeight(20f, 18f), 18f);
            RegionGateInteractable.Spawn(RegionId.EmeraldLake, lakeGatePos, 48f, 3, 3, _worldRoot.transform);

            Vector3 ridgeGatePos = new Vector3(-24f, SampleHeight(-24f, 22f), 22f);
            RegionGateInteractable.Spawn(RegionId.AmberRidge, ridgeGatePos, -45f, 4, 4, _worldRoot.transform);

            Vector3 peakGatePos = new Vector3(6f, SampleHeight(6f, -64f), -64f);
            RegionGateInteractable.Spawn(RegionId.CloudPeak, peakGatePos, 175f, 5, 4, _worldRoot.transform);

            // 4th Biome Iconic Landmark: CloudPeak Firewatch-style Wooden Lookout Tower at (12, -118)
            Vector3 towerPos = new Vector3(12f, SampleHeight(12f, -118f), -118f);
            var towerRoot = new GameObject("CloudPeakLookoutTower").transform;
            towerRoot.SetParent(_worldRoot.transform, false);
            towerRoot.position = towerPos;
            var timberMat = CozyVisuals.GetPbrMat("cabin.oak", new Color(0.68f, 0.52f, 0.36f), 0.24f, 0f, 0.8f);
            var cabinWallMat = CozyVisuals.GetMat("tower_wall", new Color(0.92f, 0.88f, 0.78f), 0.18f);
            var beaconGlow = CozyVisuals.GetMat("tower_beacon", new Color(1f, 0.88f, 0.48f), 0.3f, 0f, new Color(1f, 0.82f, 0.35f), 2.8f);

            CozyVisuals.CreatePart(PrimitiveType.Cube, "LegFL", towerRoot, new Vector3(-2.1f, 3.4f, 2.1f), new Vector3(0.36f, 6.8f, 0.36f), timberMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "LegFR", towerRoot, new Vector3(2.1f, 3.4f, 2.1f), new Vector3(0.36f, 6.8f, 0.36f), timberMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "LegRL", towerRoot, new Vector3(-2.1f, 3.4f, -2.1f), new Vector3(0.36f, 6.8f, 0.36f), timberMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "LegRR", towerRoot, new Vector3(2.1f, 3.4f, -2.1f), new Vector3(0.36f, 6.8f, 0.36f), timberMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "Deck", towerRoot, new Vector3(0f, 6.8f, 0f), new Vector3(5.6f, 0.28f, 5.6f), timberMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "CabinRoom", towerRoot, new Vector3(0f, 8.2f, 0f), new Vector3(3.8f, 2.5f, 3.8f), cabinWallMat);
            CozyVisuals.CreateCustomMesh("TowerRoof", CozyVisuals.GetConeMesh(), towerRoot, new Vector3(0f, 9.45f, 0f), new Vector3(5.4f, 2.2f, 5.4f), roofMat);
            CozyVisuals.CreatePart(PrimitiveType.Sphere, "BeaconLight", towerRoot, new Vector3(0f, 11.75f, 0f), Vector3.one * 0.65f, beaconGlow);
            CozyVisuals.AttachDistanceLOD(towerRoot.gameObject, 0.015f);

            // 4 Discoverable Scenic Overlook Viewpoints across all 4 biomes
            ScenicOverlookInteractable.Spawn("camp_valley", "晨霧營地觀景台", "陽光灑落整片綠谷！", new Vector3(-4.5f, SampleHeight(-4.5f, 9.5f), 9.5f), 20f, _worldRoot.transform);
            ScenicOverlookInteractable.Spawn("emerald_pier", "翠湖木棧道觀景點", "湖面波光粼粼、微風輕拂！", new Vector3(31.5f, SampleHeight(31.5f, 28.2f), 28.2f), 65f, _worldRoot.transform);
            ScenicOverlookInteractable.Spawn("amber_windmill", "琥珀風車高地", "旋轉風車與遼闊林海盡收眼底！", new Vector3(-52f, SampleHeight(-52f, 44f), 44f), 130f, _worldRoot.transform);
            ScenicOverlookInteractable.Spawn("cloud_peak", "雲端氣象觀測塔", "登頂俯瞰整座山谷盆地！", new Vector3(12f, SampleHeight(12f, -110f), -110f), 0f, _worldRoot.transform);
        }

        private void PopulateNatureAndResources()
        {
            Random.InitState(2026);
            string[] pineModels = { "Models/Nature/tree_pineDefaultA", "Models/Nature/tree_pineTallA" };
            string[] oakModels = { "Models/Nature/tree_oak", "Models/Nature/tree_detailed", "Models/Nature/tree_plateau" };
            string[] grassModels = { "Models/Nature/grass_large", "Models/Nature/grass", "Models/Nature/plant_bush" };
            string[] flowerModels = { "Models/Nature/flower_yellowA", "Models/Nature/flower_purpleA", "Models/Nature/flower_redA", "Models/Nature/mushroom_redGroup" };
            string[] rockModels = { "Models/Nature/rock_largeA", "Models/Nature/rock_tallA", "Models/Nature/rock_smallA" };

            // Authentic Realistic Conifers [BOTD] URP Forest (with native LODs + Windzone) or CC0 fallback
            var coniferCat = Resources.Load<ConiferCatalog>("Realistic/ConiferCatalog");
            bool hasRealisticConifers = coniferCat != null && coniferCat.coniferPrefabs != null && coniferCat.coniferPrefabs.Length > 0;
            if (hasRealisticConifers && coniferCat.windzonePrefab != null)
            {
                var wz = Instantiate(coniferCat.windzonePrefab, _worldRoot.transform, false);
                wz.name = "CTI_Windzone_URP";
            }

            for (int i = 0; i < 185; i++)
            {
                Vector2 p2 = Random.insideUnitCircle * 175f;
                float r = p2.magnitude;
                if (r < 17f) continue;
                if (Mathf.Abs(r - 36f) < 6.8f) continue;
                if (Vector2.Distance(p2, new Vector2(42f, 32f)) < 18.5f) continue;

                Vector3 pos = new Vector3(p2.x, SampleHeight(p2.x, p2.y) - 0.12f, p2.y);
                if (hasRealisticConifers)
                {
                    var prefab = coniferCat.coniferPrefabs[i % coniferCat.coniferPrefabs.Length];
                    if (prefab != null)
                    {
                        var treeGo = Instantiate(prefab, _worldRoot.transform, false);
                        treeGo.name = $"Conifer_{i}";
                        treeGo.transform.position = pos;
                        treeGo.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                        treeGo.transform.localScale = Vector3.one * Random.Range(0.85f, 1.35f);
                        continue;
                    }
                }

                float scale = Random.Range(2.3f, 3.8f);
                string path = (i % 3 == 0) ? oakModels[i % oakModels.Length] : pineModels[i % pineModels.Length];
                var fallbackTree = CozyVisuals.InstantiateCC0Model(path, $"Tree_{i}", _worldRoot.transform, pos, new Vector3(0f, Random.Range(0f, 360f), 0f), Vector3.one * scale);
                CozyVisuals.AttachDistanceLOD(fallbackTree, 0.022f);
            }

            // Wildflower, mushroom & forest bush accents (GPU GrassInstancer owns the 3,000 grass tufts cleanly!)
            _swayTufts.Clear();
            _swayBaseYaw.Clear();
            _swayPhase.Clear();
            var foliageRoot = new GameObject("SwayingMeadowFoliage").transform;
            foliageRoot.SetParent(_worldRoot.transform, false);
            for (int i = 0; i < 110; i++)
            {
                Vector2 p2 = Random.insideUnitCircle * 115f;
                if (Vector2.Distance(p2, new Vector2(42f, 32f)) < 16f) continue;
                if (Mathf.Abs(p2.magnitude - 36f) < 4.5f) continue;
                Vector3 pos = new Vector3(p2.x, SampleHeight(p2.x, p2.y) - 0.03f, p2.y);
                float yaw = Random.Range(0f, 360f);

                GameObject tuft;
                if (i % 4 == 0)
                {
                    float sc = Random.Range(1.2f, 1.9f);
                    tuft = CozyVisuals.InstantiateCC0Model("Models/Nature/plant_bush", $"Bush_{i}", foliageRoot, pos, new Vector3(0f, yaw, 0f), Vector3.one * sc, true, false);
                }
                else
                {
                    float sc = Random.Range(1.1f, 1.7f);
                    tuft = CozyVisuals.InstantiateCC0Model(flowerModels[i % flowerModels.Length], $"Flower_{i}", foliageRoot, pos, new Vector3(0f, yaw, 0f), Vector3.one * sc, true, false);
                }

                if (tuft != null && i % 2 == 0)
                {
                    _swayTufts.Add(tuft.transform);
                    _swayBaseYaw.Add(yaw);
                    _swayPhase.Add(pos.x * 0.14f + pos.z * 0.11f);
                }
            }

            // Scenic hillside CC0 boulders
            for (int i = 0; i < 26; i++)
            {
                Vector2 p2 = Random.insideUnitCircle * 92f;
                if (p2.magnitude < 20f || Mathf.Abs(p2.magnitude - 36f) < 6f) continue;
                Vector3 pos = new Vector3(p2.x, SampleHeight(p2.x, p2.y) - 0.08f, p2.y);
                float sc = Random.Range(1.8f, 3.4f);
                var rockGo = CozyVisuals.InstantiateCC0Model(rockModels[i % rockModels.Length], $"HillRock_{i}", _worldRoot.transform, pos, new Vector3(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc);
                CozyVisuals.AttachDistanceLOD(rockGo, 0.025f);
            }

            // Starter gatherable resources right near camp
            SpawnNodeAt(ResourceType.Wood, new Vector2(-10f, 7f));
            SpawnNodeAt(ResourceType.Wood, new Vector2(-13f, -5f));
            SpawnNodeAt(ResourceType.Stone, new Vector2(11f, -6f));
            SpawnNodeAt(ResourceType.Stone, new Vector2(14f, 9f));
            SpawnNodeAt(ResourceType.Berry, new Vector2(-7f, -11f));
            SpawnNodeAt(ResourceType.Fiber, new Vector2(8f, 13f));
            SpawnNodeAt(ResourceType.Fiber, new Vector2(-12f, 12f));

            // Scattered biome-themed resources across all 3 regions
            for (int i = 0; i < 54; i++)
            {
                Vector2 p2 = Random.insideUnitCircle * 92f;
                if (p2.magnitude < 16f) continue;
                if (Vector2.Distance(p2, new Vector2(42f, 32f)) < 17f) continue;
                RegionId reg = RegionSystem.GetRegionAt(new Vector3(p2.x, 0f, p2.y));
                ResourceType t;
                if (reg == RegionId.EmeraldLake)
                    t = (i % 3 == 0) ? ResourceType.Quartz : ((i % 3 == 1) ? ResourceType.Wood : ResourceType.Fiber);
                else if (reg == RegionId.AmberRidge)
                    t = (i % 3 == 0) ? ResourceType.Scrap : ((i % 3 == 1) ? ResourceType.Quartz : ResourceType.Stone);
                else
                    t = (ResourceType)(i % 4); // Wood, Stone, Berry, Fiber
                SpawnNodeAt(t, p2);
            }
        }

        private void SpawnNodeAt(ResourceType type, Vector2 p2)
        {
            Vector3 pos = new Vector3(p2.x, SampleHeight(p2.x, p2.y), p2.y);
            var node = GatherableNode.Spawn(type, pos);
            node.transform.SetParent(_worldRoot.transform, true);
        }
    }
}
