Shader "RideADino/BlockLitTransparent" {
	Properties {
		_BaseColor ("Color", Color) = (1,1,1,0.5)
		_BaseMap ("Detail", 2D) = "white" {}
		[HideInInspector] _CullMode ("Cull", Float) = 2
	}
	SubShader {
		Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
		Pass {
			Name "ForwardLit"
			Tags { "LightMode"="UniversalForward" }
			Blend SrcAlpha OneMinusSrcAlpha
			ZWrite Off
			Cull [_CullMode]
			HLSLPROGRAM
			#pragma vertex LitVert
			#pragma fragment LitFrag
			#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
			#pragma multi_compile_fog
			#define ALBEDO_TEX _BaseMap
			#define ALBEDO_COL _BaseColor
			#include "Assets/_Game/Shaders/RippedLit.hlsl"
			ENDHLSL
		}
	}
}
