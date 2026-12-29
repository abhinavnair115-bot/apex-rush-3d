using UnityEngine;

namespace ApexRush
{
    [RequireComponent(typeof(Camera))]
    public class MotionBlurEffect : MonoBehaviour
    {
        public float blurStrength;
        Material blurMat;

        void OnEnable()
        {
            var sh = Shader.Find("ApexRush/RadialMotionBlur");
            if (sh != null) blurMat = new Material(sh);
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (blurMat == null || blurStrength < 0.001f)
            {
                Graphics.Blit(src, dst);
                return;
            }
            blurMat.SetFloat("_BlurStrength", blurStrength);
            Graphics.Blit(src, dst, blurMat);
        }
    }
}
