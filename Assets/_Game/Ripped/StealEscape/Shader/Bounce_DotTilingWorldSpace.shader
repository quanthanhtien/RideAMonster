Shader "Bounce/DotTilingWorldSpace" {
	Properties {
		_Color ("Color", Vector) = (1,1,1,1)
		[NoScaleOffset] _Albedo ("Albedo", 2D) = "white" {}
		[NoScaleOffset] [Normal] _NormalMap ("NormalMap", 2D) = "bump" {}
		[NoScaleOffset] _Checker ("Checker", 2D) = "white" {}
		[Toggle(_IS_DOT)] _IS_DOT ("Is Dot", Float) = 0
		[Toggle(_IS_NORMAL)] _IS_NORMAL ("Is Normal", Float) = 0
		_Tiling ("Tiling", Float) = 0
		_Emission ("Emission", Float) = 0
		[Toggle(_ISGLOW)] _ISGLOW ("IsGlow", Float) = 0
		[HDR] _Glow ("Glow", Vector) = (1,1,1,1)
		_X ("X", Float) = 0
		_Y ("Y", Float) = 0
		[NoScaleOffset] [Normal] _Triplanar_f97fcaae8b3d4f0c842caf4079c9bbc6_Texture_1_Texture2D ("Texture2D", 2D) = "bump" {}
		[HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
		[HideInInspector] _QueueControl ("_QueueControl", Float) = -1
		[HideInInspector] _XRMotionVectorsPass ("_XRMotionVectorsPass", Float) = 1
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
			#pragma shader_feature_local _ALPHATEST_ON
			#define ALBEDO_TEX _Albedo
			#define ALBEDO_COL _Color
			#define USE_TRIPLANAR
			#define NORMAL_TEX _NormalMap
			#define CHECKER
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
			#define ALBEDO_TEX _Albedo
			#define ALBEDO_COL _Color
			#define USE_TRIPLANAR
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
			#define ALBEDO_TEX _Albedo
			#define ALBEDO_COL _Color
			#define USE_TRIPLANAR
			#include "Assets/_Game/Shaders/RippedLit.hlsl"
			ENDHLSL
		}
	}
	Fallback "Universal Render Pipeline/Simple Lit"
}
