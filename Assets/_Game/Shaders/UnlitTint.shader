Shader "RideADino/UnlitTint" {
	Properties {
		_BaseColor ("Color", Color) = (1,1,1,1)
		_BaseMap ("Texture", 2D) = "white" {}
		[Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src", Float) = 5
		[Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst", Float) = 10
		_ScrollSpeed ("Scroll", Float) = 0
	}
	SubShader {
		Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
		Blend [_SrcBlend] [_DstBlend]
		ZWrite Off Cull Off
		Pass {
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
			CBUFFER_START(UnityPerMaterial)
			float4 _BaseColor; float4 _BaseMap_ST; float _ScrollSpeed;
			CBUFFER_END
			struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
			struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
			V vert(A v) { V o; UNITY_SETUP_INSTANCE_ID(v); o.p = TransformObjectToHClip(v.p.xyz); o.uv = TRANSFORM_TEX(v.uv, _BaseMap) + float2(0, _Time.y * _ScrollSpeed); o.c = v.c; return o; }
			half4 frag(V i) : SV_Target { return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor * i.c; }
			ENDHLSL
		}
	}
}
