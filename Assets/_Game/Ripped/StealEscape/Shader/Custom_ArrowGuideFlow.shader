Shader "Custom/ArrowGuideFlow" {
	Properties {
		_MainTex ("Arrow Texture (tile ngang, seamless)", 2D) = "white" {}
		_Color ("Tint Color", Vector) = (1,1,1,1)
		_ScrollSpeed ("Scroll Speed", Float) = 1
		_ArrowWorldSize ("Arrow World Size (world units / mũi tên)", Float) = 1
		[HideInInspector] _LineLength ("Line Length (set từ script)", Float) = 1
		_AlphaClip ("Alpha Clip Threshold", Range(0, 1)) = 0.1
		_FadeEdge ("Fade ở 2 đầu (0 = tắt)", Range(0, 0.5)) = 0.15
	}

	SubShader {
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
}
