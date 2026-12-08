Shader "RideADino/BlockLit" {
	Properties {
		_BaseColor ("Color", Color) = (1,1,1,1)
		_BaseMap ("Detail (Lego)", 2D) = "white" {}
		[HideInInspector] _CullMode ("Cull", Float) = 2
	}
	SubShader {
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
			#define ALBEDO_TEX _BaseMap
			#define ALBEDO_COL _BaseColor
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
			#define ALBEDO_TEX _BaseMap
			#define ALBEDO_COL _BaseColor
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
			#define ALBEDO_TEX _BaseMap
			#define ALBEDO_COL _BaseColor
			#include "Assets/_Game/Shaders/RippedLit.hlsl"
			ENDHLSL
		}
	}
}
