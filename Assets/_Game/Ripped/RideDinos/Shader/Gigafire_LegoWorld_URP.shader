Shader "Gigafire/LegoWorld_URP" {
	Properties {
		_MainTex ("Main Texture", 2D) = "white" {}
		_Tiling ("Main Texture Tiling", Float) = 1
		_Color ("Tint Color", Vector) = (1,1,1,1)
		_SecondTex ("Second Texture", 2D) = "white" {}
		_SecondTiling ("Second Texture Tiling", Float) = 1
		_SecondColor ("Second Tint Color", Vector) = (1,1,1,1)
		_BlendMode ("Blend Mode", Range(0, 4)) = 2
		_BlendStrength ("Blend Strength", Range(0, 1)) = 0.5
		_SpecularColor ("Specular Color", Vector) = (1,1,1,1)
		_Shininess ("Shininess", Range(0, 128)) = 16
		_ShadowAttenuation ("Shadow Attenuation", Range(0, 1)) = 0.5
		_Brightness ("Brightness", Range(0, 2)) = 1
		_Saturation ("Saturation", Range(0, 2)) = 1
		_MinimumLight ("Minimum Light", Range(0, 1)) = 0.1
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
			#define ALBEDO_TEX _MainTex
			#define ALBEDO_COL _Color
			#define BRIGHTNESS _Brightness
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
			#define ALBEDO_TEX _MainTex
			#define ALBEDO_COL _Color
			#define BRIGHTNESS _Brightness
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
			#define ALBEDO_TEX _MainTex
			#define ALBEDO_COL _Color
			#define BRIGHTNESS _Brightness
			#include "Assets/_Game/Shaders/RippedLit.hlsl"
			ENDHLSL
		}
	}
	Fallback "Universal Render Pipeline/Simple Lit"
}
