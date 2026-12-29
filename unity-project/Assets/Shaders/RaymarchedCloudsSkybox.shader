Shader "ApexRush/RaymarchedCloudsSkybox"
{
    Properties
    {
        _SunDir ("Sun Direction", Vector) = (0.58, 0.36, -0.72, 0)
        _HorizonColor ("Horizon Color", Color) = (0.98, 0.72, 0.46, 1)
        _ZenithColor ("Zenith Color", Color) = (0.10, 0.28, 0.56, 1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _SunDir;
            fixed4 _HorizonColor, _ZenithColor;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p), u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), u.x),
                            lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), u.x), u.y);
            }
            float fbm(float2 p)
            {
                float v = 0.0, a = 0.52;
                float2x2 rot = float2x2(0.8, -0.6, 0.6, 0.8);
                for (int i = 0; i < 4; i++) { v += a * vnoise(p); p = mul(rot, p) * 2.04; a *= 0.5; }
                return v;
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = normalize(v.vertex.xyz);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 rd = normalize(i.dir);
                float3 sd = normalize(_SunDir.xyz);
                float h = saturate(rd.y * 1.4 + 0.12);
                float3 col = lerp(_HorizonColor.rgb, _ZenithColor.rgb, smoothstep(0.0, 1.0, h));

                if (rd.y > 0.02)
                {
                    float tMin = 1.6 / rd.y, tMax = 4.6 / rd.y, dt = (tMax - tMin) / 12.0;
                    float trans = 1.0;
                    float3 acc = 0.0;
                    float mu = max(dot(rd, sd), 0.0);
                    float phase = 0.68 + 0.85 * pow(max(mu, 0.0001), 6.0);
                    float2 wind = float2(_Time.y * 0.06, _Time.y * 0.03);
                    for (int s = 0; s < 12; s++)
                    {
                        float t = tMin + (s + 0.5) * dt;
                        float3 pos = rd * t;
                        float alt = saturate((pos.y - 1.6) / 3.0);
                        float prof = smoothstep(0.0, 0.22, alt) * (1.0 - smoothstep(0.65, 1.0, alt));
                        float d = smoothstep(0.49, 0.82, fbm(pos.xz * 0.24 + wind)) * prof * 0.52;
                        if (d > 0.004)
                        {
                            float dSun = fbm((pos.xz + sd.xz * 0.75) * 0.24 + wind);
                            float sh = exp(-max(dSun - 0.45, 0.0) * 3.8);
                            float3 cLit = lerp(float3(0.56, 0.62, 0.72), float3(1.0, 0.91, 0.78), sh) * phase;
                            float ab = 1.0 - exp(-d * 1.45);
                            acc += trans * cLit * ab;
                            trans *= (1.0 - ab);
                        }
                    }
                    float fade = smoothstep(0.02, 0.16, rd.y);
                    col = col * lerp(1.0, trans, fade) + acc * fade;
                }

                float sunGlow = pow(max(dot(rd, sd), 0.0), 120.0);
                col += float3(1.0, 0.88, 0.64) * sunGlow * 1.8;
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
