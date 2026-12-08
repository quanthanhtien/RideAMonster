// Shared lit implementation used to replace ripped dummy shaders.
// Configure with defines before including:
//   ALBEDO_TEX (texture name), ALBEDO_COL (color name)
//   USE_VCOLOR, USE_TRIPLANAR (uses _Tiling/_BlendSharpness), UV_SCALE (float prop), BRIGHTNESS (float prop)
#ifndef RIPPED_LIT_INCLUDED
#define RIPPED_LIT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

#define CONCAT_ST(t) t##_ST
#define TEX_ST(t) CONCAT_ST(t)

SAMPLER(sampler_linear_repeat);
#ifdef ALBEDO_TEX
TEXTURE2D(ALBEDO_TEX);
float4 TEX_ST(ALBEDO_TEX);
#endif
#ifdef ALBEDO_COL
float4 ALBEDO_COL;
#endif
float _Cutoff;
float _MonsterLook;   // 1 on monster renderers (set by DinoFactory.ApplyMonsterLook): bright toy shading
#ifdef USE_TRIPLANAR
float _Tiling;
float _BlendSharpness;
#endif
#ifdef UV_SCALE
float UV_SCALE;
#endif
#ifdef BRIGHTNESS
float BRIGHTNESS;
#endif
#ifdef NORMAL_TEX
TEXTURE2D(NORMAL_TEX);
#endif
#ifdef CHECKER
float _X;   // checker cell size in metres (0 = off)
float _Y;   // how much darker the alternate cells are
// World-space two-tone checker on the dominant projection plane (ground: XZ, walls: ZY / XY).
float CheckerShade(float3 posWS, float3 n)
{
    if (_X <= 0.01) return 1.0;
    float3 an = abs(n);
    float3 w = posWS / _X;
    float2 q = an.y > 0.6 ? w.xz : (an.x > an.z ? w.zy : w.xy);
    float par = fmod(abs(floor(q.x) + floor(q.y)), 2.0);
    return lerp(1.0, 1.0 - _Y, par);
}
#endif

// Perturb the world normal with a tangent-space normal map (triplanar for world-space lego, UV otherwise).
float3 ApplyNormalMap(float2 uv, float3 posWS, float3 n)
{
#ifndef NORMAL_TEX
    return n;
#elif defined(USE_TRIPLANAR)
    float t = max(_Tiling, 0.0001);
    float3 w = pow(abs(n), max(_BlendSharpness, 4));
    w /= (w.x + w.y + w.z + 1e-5);
    float3 tx = UnpackNormal(SAMPLE_TEXTURE2D(NORMAL_TEX, sampler_linear_repeat, posWS.zy * t));
    float3 ty = UnpackNormal(SAMPLE_TEXTURE2D(NORMAL_TEX, sampler_linear_repeat, posWS.xz * t));
    float3 tz = UnpackNormal(SAMPLE_TEXTURE2D(NORMAL_TEX, sampler_linear_repeat, posWS.xy * t));
    tx = float3(tx.xy + n.zy, abs(tx.z) * n.x);
    ty = float3(ty.xy + n.xz, abs(ty.z) * n.y);
    tz = float3(tz.xy + n.xy, abs(tz.z) * n.z);
    return normalize(tx.zyx * w.x + ty.xzy * w.y + tz.xyz * w.z);
#else
    float3 tn = UnpackNormal(SAMPLE_TEXTURE2D(NORMAL_TEX, sampler_linear_repeat, uv));
    float3 dp1 = ddx(posWS), dp2 = ddy(posWS);
    float2 du1 = ddx(uv), du2 = ddy(uv);
    float3 dp2perp = cross(dp2, n), dp1perp = cross(n, dp1);
    float3 T = dp2perp * du1.x + dp1perp * du2.x;
    float3 B = dp2perp * du1.y + dp1perp * du2.y;
    float invmax = rsqrt(max(dot(T, T), dot(B, B)) + 1e-8);
    return normalize(tn.x * T * invmax + tn.y * B * invmax + tn.z * n);
#endif
}

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 uv : TEXCOORD0;
    float4 color : COLOR;
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    float3 normalWS : TEXCOORD2;
    float4 color : COLOR;
    float fog : TEXCOORD3;
};

float4 SampleAlbedo(float2 uv, float3 posWS, float3 nWS)
{
#ifndef ALBEDO_TEX
    return float4(1, 1, 1, 1);
#elif defined(USE_TRIPLANAR)
    float t = max(_Tiling, 0.0001);
    float3 w = pow(abs(nWS), max(_BlendSharpness, 1));
    w /= (w.x + w.y + w.z + 1e-5);
    float4 cx = SAMPLE_TEXTURE2D(ALBEDO_TEX, sampler_linear_repeat, posWS.zy * t);
    float4 cy = SAMPLE_TEXTURE2D(ALBEDO_TEX, sampler_linear_repeat, posWS.xz * t);
    float4 cz = SAMPLE_TEXTURE2D(ALBEDO_TEX, sampler_linear_repeat, posWS.xy * t);
    return cx * w.x + cy * w.y + cz * w.z;
#else
    float4 st = TEX_ST(ALBEDO_TEX);
    if (st.x == 0 && st.y == 0) st = float4(1, 1, 0, 0);
    float2 suv = uv * st.xy + st.zw;
    #ifdef UV_SCALE
    suv *= max(UV_SCALE, 0.0001);
    #endif
    return SAMPLE_TEXTURE2D(ALBEDO_TEX, sampler_linear_repeat, suv);
#endif
}

Varyings LitVert(Attributes v)
{
    Varyings o;
    VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
    o.positionCS = p.positionCS;
    o.positionWS = p.positionWS;
    o.normalWS = TransformObjectToWorldNormal(v.normalOS);
    o.uv = v.uv;
    o.color = v.color;
    o.fog = ComputeFogFactor(p.positionCS.z);
    return o;
}

half4 LitFrag(Varyings i) : SV_Target
{
    float3 n = normalize(i.normalWS);
    float4 albedo = SampleAlbedo(i.uv, i.positionWS, n);
#ifdef CHECKER
    albedo.rgb *= CheckerShade(i.positionWS, n);
#endif
    n = ApplyNormalMap(i.uv, i.positionWS, n);
#ifdef ALBEDO_COL
    albedo *= ALBEDO_COL;
#endif
#ifdef USE_VCOLOR
    albedo.rgb *= i.color.rgb;
#endif
#ifdef BRIGHTNESS
    albedo.rgb *= BRIGHTNESS;
#endif
#ifdef _ALPHATEST_ON
    clip(albedo.a - _Cutoff);
#endif
    float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
    Light mainLight = GetMainLight(shadowCoord);
    float ndl = dot(n, mainLight.direction) * 0.5 + 0.5;       // half-lambert, keeps the toy look bright
    float shadow = lerp(0.55, 1.0, mainLight.shadowAttenuation);
    float3 diffuse = mainLight.color * (ndl * ndl) * shadow;
    float3 ambient = max(SampleSH(n), 0.16) * 0.9;
    uint count = GetAdditionalLightsCount();
    for (uint li = 0; li < count; li++)
    {
        Light l = GetAdditionalLight(li, i.positionWS);
        diffuse += l.color * l.distanceAttenuation * saturate(dot(n, l.direction));
    }
    float3 col = albedo.rgb * (diffuse + ambient);
    if (_MonsterLook > 0.5)
    {
        // toy look like the reference: bright flat colours, soft two-step shading, sky-tinted fill, thin rim light
        float3 V = normalize(GetWorldSpaceViewDir(i.positionWS));
        float band = smoothstep(0.3, 0.7, ndl);
        float lit = lerp(0.66, 0.9, band) * lerp(0.8, 1.0, mainLight.shadowAttenuation);   // toned down (user: too bright)
        float3 fill = lerp(float3(0.9, 0.95, 1.05), float3(1.0, 1.0, 1.0), band);
        col = albedo.rgb * lit * fill * lerp(1.0, mainLight.color, 0.25);
        float lum = dot(col, float3(0.299, 0.587, 0.114));
        col = max(0, lerp(lum.xxx, col, 1.18));                       // richer colour, no grey cast
        float rim = pow(1.0 - saturate(dot(n, V)), 3.0) * 0.06;
        col += rim * lerp(albedo.rgb, 1.0, 0.3);
    }
    col = MixFog(col, i.fog);
    return half4(col, albedo.a);
}

// ---------- shadow caster / depth ----------
float3 _LightDirection;
float3 _LightPosition;

struct ShadowAttributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
struct ShadowVaryings { float4 positionCS : SV_POSITION; };

ShadowVaryings ShadowVert(ShadowAttributes v)
{
    ShadowVaryings o;
    float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
    float3 nWS = TransformObjectToWorldNormal(v.normalOS);
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 dir = normalize(_LightPosition - posWS);
#else
    float3 dir = _LightDirection;
#endif
    float4 cs = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, dir));
#if UNITY_REVERSED_Z
    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
#else
    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
#endif
    o.positionCS = cs;
    return o;
}

ShadowVaryings DepthVert(ShadowAttributes v)
{
    ShadowVaryings o;
    o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
    return o;
}

half4 EmptyFrag(ShadowVaryings i) : SV_Target { return 0; }

#endif
