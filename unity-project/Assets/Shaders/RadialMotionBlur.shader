Shader "ApexRush/RadialMotionBlur"
{
    Properties
    {
        _MainTex ("Scene", 2D) = "white" {}
        _BlurStrength ("Blur Strength", Range(0, 0.05)) = 0.0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _BlurStrength;

            fixed4 frag(v2f_img i) : SV_Target
            {
                if (_BlurStrength < 0.001) return tex2D(_MainTex, i.uv);
                float2 dir = i.uv - float2(0.5, 0.48);
                fixed4 acc = 0;
                float wSum = 0;
                for (int k = 0; k < 7; k++)
                {
                    float t = k / 6.0;
                    float w = 1.0 - t * 0.55;
                    acc += tex2D(_MainTex, saturate(i.uv - dir * (t * _BlurStrength))) * w;
                    wSum += w;
                }
                return acc / wSum;
            }
            ENDCG
        }
    }
}
