Shader "Shader Graphs/Galaxy" {
	Properties {
		[HDR] _GalaxyColor ("GalaxyColor", Vector) = (0,0,0,1)
		[HDR] _StarColor ("StarColor", Vector) = (1,1,1,1)
		_starObjj ("starObjj", Vector) = (0,0,0,0)
		_FresnelPower ("FresnelPower", Float) = 2
		[HDR] _FresnelCplor ("FresnelCplor", Vector) = (1,1,1,1)
		_FresnelSpeed_1 ("FresnelSpeed (1)", Vector) = (0,0,0,0)
		_Scale ("Scale", Float) = 20
		_noisePower ("noisePower", Float) = 4.14
		[NoScaleOffset] _SampleReflectedCubemap_c325adebab7c4fbfb68ffee907347232_Cube_1_Cubemap ("Cubemap", Cube) = "" {}
		[NoScaleOffset] _SampleReflectedCubemap_8030047a962a4f789abf4d56ea90a1d4_Cube_1_Cubemap ("Cubemap", Cube) = "" {}
		[HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
		[HideInInspector] _QueueControl ("_QueueControl", Float) = -1
		[HideInInspector] _XRMotionVectorsPass ("_XRMotionVectorsPass", Float) = 1
	}

	SubShader {
		Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
		Pass {
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			float4 _FresnelCplor; float _FresnelPower;
			struct A { float4 p : POSITION; float3 n : NORMAL; };
			struct V { float4 p : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; };
			V vert(A v) { V o; o.p = TransformObjectToHClip(v.p.xyz); o.n = TransformObjectToWorldNormal(v.n); o.w = TransformObjectToWorld(v.p.xyz); return o; }
			half4 frag(V i) : SV_Target {
				float3 view = normalize(GetWorldSpaceViewDir(i.w));
				float rim = pow(1 - saturate(dot(normalize(i.n), view)), max(_FresnelPower, 0.5));
				float3 baseCol = float3(0.08, 0.03, 0.2) + 0.15 * sin(i.w * 0.7 + _Time.y);
				return half4(baseCol + _FresnelCplor.rgb * rim * 2, 1);
			}
			ENDHLSL
		}
	}
}
