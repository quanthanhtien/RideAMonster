// Pale hazy sky like the reference video: milky white horizon fading to a soft light blue zenith,
// with a few procedural soft cloud puffs. Cheap enough for mobile.
Shader "RideADino/SkyGradient"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.62, 0.78, 0.95, 1)
        _Horizon ("Horizon", Color) = (0.9, 0.93, 0.94, 1)
        _Ground ("Below horizon", Color) = (0.86, 0.9, 0.88, 1)
        _Exponent ("Gradient exponent", Range(0.2, 4)) = 0.8
        _CloudColor ("Cloud colour", Color) = (1, 1, 1, 1)
        _CloudAmount ("Cloud amount", Range(0, 1)) = 0.45
        _CloudScale ("Cloud scale", Float) = 2.2
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Zenith, _Horizon, _Ground, _CloudColor;
            float _Exponent, _CloudAmount, _CloudScale;

            struct A { float4 pos : POSITION; };
            struct V { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            V vert(A v)
            {
                V o;
                o.pos = TransformObjectToHClip(v.pos.xyz);
                o.dir = v.pos.xyz;
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }
            float fbm(float2 p) { float s = 0, a = 0.5; for (int k = 0; k < 4; k++) { s += a * vnoise(p); p *= 2.03; a *= 0.5; } return s; }

            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                float3 col = h >= 0 ? lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(h), _Exponent)) : _Ground.rgb;
                // soft clouds projected on a dome, fading out near the horizon
                if (h > 0.02)
                {
                    float2 uv = d.xz / (h + 0.25) * _CloudScale;
                    float c = fbm(uv + _Time.y * 0.004);
                    c = smoothstep(1 - _CloudAmount, 1 - _CloudAmount + 0.25, c) * smoothstep(0.02, 0.25, h);
                    col = lerp(col, _CloudColor.rgb, c * 0.85);
                }
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
