"""Rewrite ripped dummy shaders in place (keeping file + .meta GUID) with working URP code.
Usage: python -I gen_shaders.py <dir containing copied Shader folders...>
It walks the given root, finds *.shader with //DummyShaderTextExporter, and replaces the body
based on the shader name. Properties block from the original is preserved so materials keep values.
"""
import os, re, sys

LIT = {
    # name: defines
    'JumpForAnimals/BaseWall Combined AutoTiling': ['ALBEDO_TEX _BaseMap', 'ALBEDO_COL _BaseColor', 'USE_TRIPLANAR'],
    'Universal Render Pipeline/AutoTiling Lit': ['ALBEDO_TEX _BaseMap', 'ALBEDO_COL _BaseColor', 'USE_TRIPLANAR'],
    'Bounce/Problox/VertexColorShader': ['ALBEDO_TEX _BaseMap', 'ALBEDO_COL _BaseColor', 'USE_VCOLOR', 'NORMAL_TEX _BumpMap'],
    'Bounce/Problox/SurfaceProboxBatched': ['ALBEDO_TEX _BaseMap', 'ALBEDO_COL _BaseColor', 'USE_VCOLOR', 'NORMAL_TEX _BumpMap'],
    'Game/VertexColorOpaque': ['ALBEDO_TEX _BaseMap', 'ALBEDO_COL _BaseColor', 'USE_VCOLOR', 'NORMAL_TEX _BumpMap'],
    'JumpForAnimals/Jump_SurfaceCharacterShader': ['ALBEDO_TEX _BaseMap', 'ALBEDO_COL _BaseColor'],
    'OmniShade/Standard URP': ['ALBEDO_TEX _MainTex', 'ALBEDO_COL _Color', 'BRIGHTNESS _Brightness'],
    'Gigafire/LegoWorld_URP_Simple': ['ALBEDO_TEX _MainTex', 'ALBEDO_COL _Color', 'BRIGHTNESS _Brightness'],
    'Gigafire/LegoWorld_URP': ['ALBEDO_TEX _MainTex', 'ALBEDO_COL _Color', 'BRIGHTNESS _Brightness'],
    'Bounce/ScrollMoving': ['ALBEDO_TEX _Albedo'],
    'Game/PickaxeVertexColor': ['ALBEDO_COL _Tint', 'USE_VCOLOR'],
    'Bounce/DotTilingWorldSpace': ['ALBEDO_TEX _Albedo', 'ALBEDO_COL _Color', 'USE_TRIPLANAR', 'NORMAL_TEX _NormalMap', 'CHECKER'],
    'Bounce/Probox/VertexColorShader': ['ALBEDO_TEX _BaseMap', 'ALBEDO_COL _BaseColor', 'USE_VCOLOR', 'NORMAL_TEX _BumpMap'],
    'Shader Graphs/ScrollMoving': ['ALBEDO_TEX _Albedo'],
}

LIT_BODY = '''	SubShader {
		Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
		Pass {
			Name "ForwardLit"
			Tags { "LightMode"="UniversalForward" }
			Cull [_CullMode]
			HLSLPROGRAM
			#pragma vertex LitVert
			#pragma fragment LitFrag
			#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
			#pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
			#pragma multi_compile_fragment _ _SHADOWS_SOFT
			#pragma multi_compile_fog
			#pragma shader_feature_local _ALPHATEST_ON
%DEFINES%
			#include "Assets/_Game/Shaders/RippedLit.hlsl"
			ENDHLSL
		}
		Pass {
			Name "ShadowCaster"
			Tags { "LightMode"="ShadowCaster" }
			ZWrite On ZTest LEqual ColorMask 0
			HLSLPROGRAM
			#pragma vertex ShadowVert
			#pragma fragment EmptyFrag
			#pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
%DEFINES%
			#include "Assets/_Game/Shaders/RippedLit.hlsl"
			ENDHLSL
		}
		Pass {
			Name "DepthOnly"
			Tags { "LightMode"="DepthOnly" }
			ZWrite On ColorMask R
			HLSLPROGRAM
			#pragma vertex DepthVert
			#pragma fragment EmptyFrag
%DEFINES%
			#include "Assets/_Game/Shaders/RippedLit.hlsl"
			ENDHLSL
		}
	}
	Fallback "Universal Render Pipeline/Simple Lit"
'''

ADDITIVE_BODY = '''	SubShader {
		Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
		Blend SrcAlpha One
		ZWrite Off Cull Off
		Pass {
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			float _Intensity; float4 _ColorA; float4 _ColorB; float _Scroll; float _Repeat;
			struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
			struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
			V vert(A v) { V o; o.p = TransformObjectToHClip(v.p.xyz); o.uv = v.uv; o.c = v.c; return o; }
			half4 frag(V i) : SV_Target {
				float inten = _Intensity > 0 ? _Intensity : 1;
				float4 grad = (_ColorA.a + _ColorB.a) > 0 ? lerp(_ColorA, _ColorB, i.uv.x) : float4(1,1,1,1);
				float2 d = i.uv - 0.5;
				float soft = saturate(1 - length(d) * 2);
				float stripe = 0.75 + 0.25 * sin((i.uv.x * max(_Repeat,1) - _Time.y * _Scroll) * 6.2831);
				float a = i.c.a * grad.a * max(soft, (1 - abs(d.y) * 2) * stripe);
				return half4(i.c.rgb * grad.rgb * inten, saturate(a));
			}
			ENDHLSL
		}
	}
'''

SKY_BODY = '''	SubShader {
		Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
		Cull Off ZWrite Off
		Pass {
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"
			TEXTURECUBE(_Day); SAMPLER(sampler_Day);
			float4 _Day_HDR; float4 _DayTint; float _DayExposure; float _DayRotation;
			struct A { float4 p : POSITION; };
			struct V { float4 p : SV_POSITION; float3 dir : TEXCOORD0; };
			float3 RotY(float3 v, float deg) { float r = deg * PI / 180; float s = sin(r), c = cos(r); return float3(c*v.x - s*v.z, v.y, s*v.x + c*v.z); }
			V vert(A v) { V o; o.p = TransformObjectToHClip(v.p.xyz); o.dir = RotY(v.p.xyz, _DayRotation); return o; }
			half4 frag(V i) : SV_Target {
				float4 c = SAMPLE_TEXTURECUBE(_Day, sampler_Day, i.dir);
				float3 col = (max(_Day_HDR.x, 0.0001) * pow(max((_Day_HDR.w == 1 ? c.a : 1), 0.0001), _Day_HDR.y == 0 ? 1 : _Day_HDR.y) * c.rgb) * _DayTint.rgb * 2 * _DayExposure;
				return half4(col, 1);
			}
			ENDHLSL
		}
	}
'''

OUTLINE_BODY = '''	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry+10" "RenderPipeline"="UniversalPipeline" }
		Pass {
			Tags { "LightMode"="SRPDefaultUnlit" }
			Cull Front
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			float4 _Color; float _Width;
			struct A { float4 p : POSITION; float3 n : NORMAL; };
			struct V { float4 p : SV_POSITION; };
			V vert(A v) { V o; o.p = TransformObjectToHClip(v.p.xyz + normalize(v.n) * _Width); return o; }
			half4 frag(V i) : SV_Target { return half4(_Color.rgb, 1); }
			ENDHLSL
		}
	}
'''

GALAXY_BODY = '''	SubShader {
		Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
		Pass {
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			float4 _RimColor; float _RimExp;
			struct A { float4 p : POSITION; float3 n : NORMAL; };
			struct V { float4 p : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; };
			V vert(A v) { V o; o.p = TransformObjectToHClip(v.p.xyz); o.n = TransformObjectToWorldNormal(v.n); o.w = TransformObjectToWorld(v.p.xyz); return o; }
			half4 frag(V i) : SV_Target {
				float3 view = normalize(GetWorldSpaceViewDir(i.w));
				float rim = pow(1 - saturate(dot(normalize(i.n), view)), max(_RimExp, 0.5));
				float3 baseCol = float3(0.08, 0.03, 0.2) + 0.15 * sin(i.w * 0.7 + _Time.y);
				return half4(baseCol + _RimColor.rgb * rim * 2, 1);
			}
			ENDHLSL
		}
	}
'''

ARROW_BODY = '''	SubShader {
		Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
		Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
		Pass {
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
			float4 _Color; float _ScrollSpeed;
			struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
			struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
			V vert(A v) { V o; o.p = TransformObjectToHClip(v.p.xyz); o.uv = v.uv; return o; }
			half4 frag(V i) : SV_Target { float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(i.uv.x - _Time.y * _ScrollSpeed, i.uv.y)) * _Color; return c; }
			ENDHLSL
		}
	}
'''

GALAXY2_BODY = GALAXY_BODY.replace('_RimColor', '_FresnelCplor').replace('_RimExp', '_FresnelPower')

SPECIAL = {
    'Custom/ArrowGuideFlow': ARROW_BODY,
    'Shader Graphs/Galaxy': GALAXY2_BODY,
    'Game/HullOutline': OUTLINE_BODY,
    'SineVFX/GalaxyMaterials/SG/GalaxyMaterial': GALAXY_BODY,
    'Game/ToolFxParticle': ADDITIVE_BODY,
    'Game/PetAuraParticle': ADDITIVE_BODY,
    'Game/Trail': ADDITIVE_BODY,
    'Skybox/Day Galaxy Blend': SKY_BODY,
}


def extract_properties(txt):
    start = txt.find('Properties {')
    if start < 0:
        return '\tProperties {\n\t}\n'
    depth, i = 0, start
    while i < len(txt):
        if txt[i] == '{':
            depth += 1
        elif txt[i] == '}':
            depth -= 1
            if depth == 0:
                return '\t' + txt[start:i + 1] + '\n'
        i += 1
    raise ValueError('bad properties')


def main(root):
    done = []
    for dp, _, fs in os.walk(root):
        for f in fs:
            if not f.endswith('.shader'):
                continue
            p = os.path.join(dp, f)
            txt = open(p, encoding='utf-8', errors='ignore').read()
            if 'DummyShaderTextExporter' not in txt:
                continue
            name = re.match(r'\s*Shader\s+"([^"]+)"', txt).group(1)
            props = extract_properties(txt)
            # drop lightmap 2DArray props, they confuse nothing but add noise
            props = '\n'.join(l for l in props.split('\n') if 'unity_Lightmaps' not in l and 'unity_ShadowMasks' not in l and 'unity_LightmapsInd' not in l) + '\n'
            if name in LIT:
                props = props.rstrip().rstrip('}') + '\t\t[HideInInspector] _CullMode ("Cull", Float) = 2\n\t}\n'
                defines = '\n'.join('\t\t\t#define ' + d for d in LIT[name])
                body = LIT_BODY.replace('%DEFINES%', defines)
            elif name in SPECIAL:
                body = SPECIAL[name]
            else:
                print('UNHANDLED', name, p)
                continue
            out = 'Shader "%s" {\n%s%s}\n' % (name, props, body)
            open(p, 'w', encoding='utf-8', newline='\n').write(out)
            done.append(name)
    print('rewrote', len(done), sorted(done))


if __name__ == '__main__':
    main(sys.argv[1])
