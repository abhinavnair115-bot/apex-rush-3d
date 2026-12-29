using System.Collections.Generic;
using UnityEngine;

namespace ApexRush
{
    /// <summary>
    /// Auto-bootstraps the complete Apex Rush 3D procedural scene on Awake:
    /// raymarched cloud skybox, exponential-squared fog, baked lighting setup,
    /// procedural textures & emissive materials, GPU-instanced forest/beacons,
    /// 4 GT cars, dynamic audio synth, motion blur camera, and mobile touch controls.
    /// </summary>
    public class RaceManager : MonoBehaviour
    {
        public static RaceManager Instance { get; private set; }
        public List<TrackFrame> frames;
        public float totalLen;
        public List<RaceCarController> cars = new List<RaceCarController>();
        public RaceCarController player;
        Camera mainCam;
        MotionBlurEffect motionBlur;
        ProceduralAudio audioSynth;
        bool racing;
        float raceTime, countdown = 3.2f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (FindObjectOfType<RaceManager>() != null) return;
            var go = new GameObject("ApexRushBootstrap");
            go.AddComponent<RaceManager>();
        }

        void Awake()
        {
            Instance = this;
            SetupEnvironment();
            BuildScene();
        }

        void SetupEnvironment()
        {
            // Exponential-squared golden-hour fog
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.76f, 0.72f, 0.66f);
            RenderSettings.fogDensity = 0.0029f;

            // Raymarched volumetric clouds skybox shader
            var skySh = Shader.Find("ApexRush/RaymarchedCloudsSkybox");
            if (skySh != null) RenderSettings.skybox = new Material(skySh);

            // Baked-friendly directional golden-hour sun
            var sunGo = new GameObject("SunLight");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.88f, 0.70f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.lightmapBakeType = LightmapBakeType.Mixed;
            sunGo.transform.rotation = Quaternion.Euler(28f, 38f, 0f);
        }

        void BuildScene()
        {
            frames = ProceduralModels.BuildSpline(out totalLen);

            var asphalt = ProceduralTextures.CreateAsphaltAlbedo();
            var asphaltNrm = ProceduralTextures.CreateNormalFromHeight(asphalt, 3.0f);
            var grass = ProceduralTextures.CreateGrassAlbedo();
            var curb = ProceduralTextures.CreateCurbAlbedo();
            var emissiveMap = ProceduralTextures.CreateEmissiveMap();

            var roadMat = ProceduralMaterials.CreatePBR(Color.white, asphalt, asphaltNrm, 0.08f, 0.42f);
            var grassMat = ProceduralMaterials.CreatePBR(Color.white, grass, null, 0f, 0.08f);
            var curbMat = ProceduralMaterials.CreatePBR(Color.white, curb, null, 0.05f, 0.35f);
            var emissiveHead = ProceduralMaterials.CreateEmissive(Color.white, new Color(1.0f, 0.96f, 0.84f) * 2.2f, emissiveMap);
            var emissiveTail = ProceduralMaterials.CreateEmissive(Color.red, new Color(1.0f, 0.16f, 0.10f) * 1.6f, emissiveMap, false);
            var emissiveBeacon = ProceduralMaterials.CreateEmissive(new Color(1f, 0.68f, 0.14f), new Color(1f, 0.68f, 0.14f) * 2.0f, emissiveMap);

            // Static world meshes (flagged for Baked GI lightmapping!)
            MakeStaticPart("Asphalt", ProceduralModels.BuildRoadMesh(frames, totalLen, -ProceduralModels.RoadHalfW, ProceduralModels.RoadHalfW, 0f, 0.10f), roadMat);
            MakeStaticPart("CurbLeft", ProceduralModels.BuildRoadMesh(frames, totalLen, -ProceduralModels.RoadHalfW - 1.05f, -ProceduralModels.RoadHalfW, 0.03f, 0.10f), curbMat);
            MakeStaticPart("CurbRight", ProceduralModels.BuildRoadMesh(frames, totalLen, ProceduralModels.RoadHalfW, ProceduralModels.RoadHalfW + 1.05f, 0.03f, 0.10f), curbMat);
            MakeStaticPart("GrassLeft", ProceduralModels.BuildRoadMesh(frames, totalLen, -ProceduralModels.RoadHalfW - 22f, -ProceduralModels.RoadHalfW - 1.05f, -0.08f, 0.06f), grassMat);
            MakeStaticPart("GrassRight", ProceduralModels.BuildRoadMesh(frames, totalLen, ProceduralModels.RoadHalfW + 1.05f, ProceduralModels.RoadHalfW + 22f, -0.08f, 0.06f), grassMat);

            // GPU-Instanced Pine Forest
            var treeMats = new List<Matrix4x4>();
            float outer = ProceduralModels.RoadHalfW + ProceduralModels.ShoulderW + 5f;
            for (int i = 0; i < frames.Count; i += 4)
            {
                var f = frames[i];
                float side = (i % 8 == 0) ? -1f : 1f;
                Vector3 p = f.pos + f.right * (side * (outer + (i * 19 % 14)));
                float s = 0.85f + (i * 7 % 5) * 0.1f;
                treeMats.Add(Matrix4x4.TRS(p, Quaternion.Euler(0, i * 25f, 0), Vector3.one * s));
            }
            var forest = new GameObject("InstancedPineForest").AddComponent<InstancedPropRenderer>();
            forest.mesh = ProceduralModels.BuildPineTreeMesh();
            forest.material = grassMat;
            forest.SetInstances(treeMats);

            // Emissive corner beacons (GPU instanced)
            var beaconMats = new List<Matrix4x4>();
            for (int i = 0; i < frames.Count; i += 4)
            {
                var f = frames[i];
                if (Mathf.Abs(f.turn) < 0.022f) continue;
                float outSide = f.turn > 0 ? -1f : 1f;
                Vector3 p = f.pos + f.right * (outSide * (ProceduralModels.RoadHalfW + 4.8f)) + Vector3.up * 1.4f;
                beaconMats.Add(Matrix4x4.TRS(p, Quaternion.LookRotation(f.fwd), new Vector3(1.5f, 0.85f, 0.25f)));
            }
            var beacons = new GameObject("InstancedBeacons").AddComponent<InstancedPropRenderer>();
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beacons.mesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);
            beacons.material = emissiveBeacon;
            beacons.SetInstances(beaconMats);

            // Spawn 4 GT Sports Cars on grid
            Color[] colors = {
                new Color(0.98f, 0.39f, 0.14f),
                new Color(0.16f, 0.52f, 0.96f),
                new Color(0.12f, 0.80f, 0.58f),
                new Color(0.90f, 0.22f, 0.32f)
            };
            string[] names = { "PlayerGT", "Rival_VEX", "Rival_KAI", "Rival_SOL" };
            float[] gridS = { -18f, -12f, -6f, -2f };
            float[] gridD = { -2.8f, 2.8f, -2.8f, 2.8f };
            float[] skills = { 0.95f, 0.90f, 0.86f, 0.82f };

            for (int i = 0; i < 4; i++)
            {
                var go = ProceduralModels.BuildGTCar(names[i], colors[i], emissiveHead, emissiveTail, out Transform tailLed);
                var cc = go.AddComponent<RaceCarController>();
                cc.isPlayer = (i == 0);
                cc.baseSkill = skills[i];
                cc.trackS = (gridS[i] + totalLen) % totalLen;
                cc.totalS = gridS[i];
                cc.lateralD = gridD[i];
                cc.tailLed = tailLed;
                cc.AttachFX();
                cars.Add(cc);
            }
            player = cars[0];

            // Camera + Motion Blur post-process + Audio synth
            mainCam = Camera.main;
            if (mainCam == null)
            {
                var cGo = new GameObject("Main Camera");
                cGo.tag = "MainCamera";
                mainCam = cGo.AddComponent<Camera>();
            }
            mainCam.farClipPlane = 820f;
            motionBlur = mainCam.gameObject.AddComponent<MotionBlurEffect>();
            audioSynth = gameObject.AddComponent<ProceduralAudio>();
        }

        void MakeStaticPart(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.isStatic = true;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (!racing)
            {
                countdown -= dt;
                if (countdown <= 0f) racing = true;
            }
            else raceTime += dt;

            float steer = Input.GetAxis("Horizontal");
            float throttle = Input.GetAxis("Vertical");
            bool drift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            bool nitro = Input.GetKey(KeyCode.Space);

            // Simple mobile touch support
            if (Input.touchCount > 0)
            {
                throttle = 1f;
                var t = Input.GetTouch(0);
                steer = (t.position.x / Screen.width) * 2f - 1f;
            }

            foreach (var c in cars)
                c.Step(dt, frames, totalLen, racing, player.totalS, steer, throttle, drift, nitro);

            // Chase Camera + dynamic FOV & radial Motion Blur
            var f = RaceCarController.Sample(frames, totalLen, player.trackS);
            float distBack = player.nitroActive ? 11.4f : 9.6f;
            Vector3 desired = player.transform.position - f.fwd * distBack + Vector3.up * 4.2f;
            mainCam.transform.position = Vector3.Lerp(mainCam.transform.position, desired, dt * 9f);
            mainCam.transform.LookAt(player.transform.position + f.fwd * 14f + Vector3.up * 1.2f);
            mainCam.fieldOfView = Mathf.Lerp(mainCam.fieldOfView, player.nitroActive ? 76f : 62f, dt * 5f);
            motionBlur.blurStrength = racing ? Mathf.Clamp01((player.speed - 36f) / 48f) * (player.nitroActive ? 0.032f : 0.015f) : 0f;

            audioSynth.engineActive = racing;
            audioSynth.speedRatio = Mathf.Clamp01(Mathf.Abs(player.speed) / 66f);
            audioSynth.driftAmount = player.drifting ? 1f : 0f;
            audioSynth.nitroActive = player.nitroActive;
        }
    }
}
