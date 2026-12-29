# Apex Rush 3D

A procedural 3D arcade drift racing game (**Solstice Ridge Circuit**) built with **zero external 3D/image/audio asset dependencies**.

> **Important note on the APK in Releases:**
> Unity Editor is **not** available in the automated build environment (compiling directly with Unity requires a licensed Unity Editor / GameCI license secret).
> - **`releases/apex-rush-debug.apk`** (attached to the GitHub Release) is a **real, signed, installable Android APK** built offline with Android SDK 34 (`aapt2`, `javac`, `d8`, `zipalign`, `apksigner`) wrapping the full offline hardware-accelerated WebGL 1.0 edition of **Apex Rush**.
> - **`unity-project/`** contains the complete **Unity 2022.3 LTS C# project** implementing all of the same graphics features natively in Unity (`Mesh`, `Texture2D`, PBR `Standard` materials, `_EmissionMap`, `Graphics.DrawMeshInstanced`, `RaymarchedCloudsSkybox.shader`, `RadialMotionBlur.shader`, `Lightmapping.Bake()`, and `TrailRenderer`/`ParticleSystem`). Open it in Unity Hub (`Apex Rush -> Bake Lighting & Build Android APK`) or add `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD` secrets to run the included `.github/workflows/build-unity-apk.yml` GameCI workflow.

## Graphics & Engine Features Implemented
| Feature | WebGL / Android APK (`web/index.html`) | Unity 3D Project (`unity-project/`) |
| :--- | :--- | :--- |
| **Procedural modeling** | Closed Catmull-Rom circuit, curbs, guardrails, steel truss gantry, tiered grandstand, pines, beacons, floodlight towers, GT coupes | `ProceduralModels.cs` |
| **Procedural texture** | Offscreen 512×512 4-quadrant canvas generator (asphalt aggregate, racing-line rubber wear, FBM grass, scuffed concrete, stratified granite) | `ProceduralTextures.cs` |
| **Texture mapping** | UV-mapped `sampler2D uAtlas` with mipmaps & quadrant inset | UV-mapped `Texture2D` albedo + derived normal maps |
| **PBR material** | Cook-Torrance GGX microfacet specular, metallic/roughness, Schlick Fresnel | `ProceduralMaterials.cs` (`Standard` PBR) |
| **Emissive materials & maps** | Dedicated UV-mapped `sampler2D uEmissiveMap`, countdown gantry bar, pulsing boost pads, corner beacons, brake/drift LED taillights | `_EMISSION` + `_EmissionMap` + `BakedEmissive` GI flag |
| **Baked lighting** | Vertex AO contact darkening (gantry pillars, guardrails, curb edges, trees, car under-chassis shadow) + baked boost/gantry light pools | `BakeLightingAndBuild.cs` (`LightingSettings`, Progressive CPU GI + AO, `Lightmapping.Bake()`) |
| **Light falloff** | Physical inverse-square attenuation `1.0 / (1.0 + 0.012 * d²)` dynamic point light | Unity `LightType.Point` physical falloff headlight |
| **Exponential fog** | Exponential-squared atmospheric haze `1 - exp(-(d * density)²)` | `RenderSettings.fogMode = FogMode.ExponentialSquared` |
| **Mesh detail** | Flared wheel arches, hood scoop, rear diffuser fins, wing endplates, quad exhaust tips, open truss gantry, tiered grandstand | `ProceduralModels.cs` |
| **GPU instancing** | `ANGLE_instanced_arrays` batched pine forest, corner beacons & floodlight towers (with fallback) | `InstancedPropRenderer.cs` (`Graphics.DrawMeshInstanced`) |
| **Raymarched clouds** | Volumetric FBM cloud slab raymarch with Beer-Lambert transmittance & sun scattering | `Assets/Shaders/RaymarchedCloudsSkybox.shader` |
| **GPU particles** | Vertex-shader ring buffer (`aOrigin`, `aVel`, `aMeta`, `uTime`) for smoke, dust & nitro flames | `ParticleSystem` (`RaceCarController.cs`) |
| **Trail renderers** | Dynamic twin LED crimson/cyan fading 3D ribbon trails behind all 4 cars | Twin `TrailRenderer` components |
| **Motion blur** | NPOT-safe framebuffer 7-tap radial zoom blur scaling dynamically with speed & nitro | `Assets/Shaders/RadialMotionBlur.shader` + `MotionBlurEffect.cs` |

## Repository Layout
```
apex-rush-3d/
├── unity-project/                 # Complete Unity 2022.3 LTS procedural C# project
│   ├── Assets/Editor/             # BakeLightingAndBuild.cs (GI bake + Android APK build)
│   ├── Assets/Scripts/            # Procedural models, textures, materials, audio, AI, trails
│   ├── Assets/Shaders/            # RaymarchedCloudsSkybox.shader, RadialMotionBlur.shader
│   ├── Packages/manifest.json
│   └── ProjectSettings/ProjectVersion.txt
├── web/index.html                 # Offline single-file WebGL 1.0 edition
├── android-wrapper/               # Minimal Android SDK 34 WebView APK builder
│   ├── AndroidManifest.xml
│   ├── build-apk.sh
│   └── src/com/abhinav/apexrush/MainActivity.java
├── releases/apex-rush-debug.apk   # Signed installable Android APK (WebGL wrapper)
└── .github/workflows/
    └── build-unity-apk.yml        # Automated GameCI Unity Android APK workflow
```

## Controls
- **Desktop**: `WASD` / `Arrow Keys` drive & steer · `Shift` drift (charges N₂O) · `Space` nitro boost · `P`/`Esc` pause · `M` mute
- **Android / Touch**: On-screen `◀`/`▶` steer · `DRIFT` · `N₂O` · `GAS`

## Build the APK Locally
- **WebGL-Android Wrapper APK** (no Unity required):
  ```bash
  bash android-wrapper/build-apk.sh
  ```
- **Native Unity Android APK**:
  Open `unity-project/` in Unity Hub (`2022.3.42f1`) with **Android Build Support**, then click **Apex Rush → Bake Lighting & Build Android APK**.
