Shader "Bounce/Problox/VertexColorShader" {
	Properties {
		[HideInInspector] _Lego_WorldSpace ("Lego World Space", Float) = 0
		[HideInInspector] _Checker_WorldSpace ("Checker World Space", Float) = 0
		_BaseColor ("Color", Vector) = (1,1,1,1)
		[NoScaleOffset] _BaseMap ("Albedo", 2D) = "white" {}
		[NoScaleOffset] [Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
		[NoScaleOffset] _Checker ("Checker", 2D) = "white" {}
		_Emission_Strength ("Emission Strength", Float) = 2
		_Lego_Tiling ("Lego Tiling", Float) = 1
		_Checker_Tiling ("Checker Tiling", Float) = 1
		[HideInInspector] _VertexHeightFog ("Vertex Height Fog", Float) = 0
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
			#define ALBEDO_TEX _BaseMap
			#define ALBEDO_COL _BaseColor
			#define USE_VCOLOR
			#define NORMAL_TEX _BumpMap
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
			#define USE_VCOLOR
			#define NORMAL_TEX _BumpMap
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
			#define USE_VCOLOR
			#define NORMAL_TEX _BumpMap
			#include "Assets/_Game/Shaders/RippedLit.hlsl"
			ENDHLSL
		}
	}
	Fallback "Universal Render Pipeline/Simple Lit"
}
