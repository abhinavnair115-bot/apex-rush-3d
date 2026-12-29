using UnityEngine;

namespace ApexRush
{
    /// <summary>
    /// Creates PBR Standard materials with procedural albedo/normal/emissive maps,
    /// HDR emission keywords, and GPU instancing enabled.
    /// </summary>
    public static class ProceduralMaterials
    {
        public static Material CreatePBR(Color baseColor, Texture2D albedo, Texture2D normal, float metallic, float smoothness, bool instanced = true)
        {
            var shader = Shader.Find("Standard");
            var mat = new Material(shader)
            {
                color = baseColor,
                enableInstancing = instanced
            };
            if (albedo != null) mat.mainTexture = albedo;
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Glossiness", smoothness);
            return mat;
        }

        public static Material CreateEmissive(Color baseColor, Color hdrEmission, Texture2D emissionMap = null, bool instanced = true)
        {
            var mat = CreatePBR(baseColor, null, null, 0.1f, 0.72f, instanced);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", hdrEmission);
            if (emissionMap != null) mat.SetTexture("_EmissionMap", emissionMap);
            // Allow baked GI emission bounce onto static asphalt!
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            return mat;
        }

        public static Material CreateCarPaint(Color bodyColor)
        {
            return CreatePBR(bodyColor, null, null, 0.72f, 0.84f, true);
        }
    }
}
