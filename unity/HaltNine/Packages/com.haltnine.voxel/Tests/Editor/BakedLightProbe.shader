Shader "Hidden/Halt Nine/Baked Light Probe"
{
    // Writes what the lookup of the voxel shader finds at one spot, so that a test can compare numbers.
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            ZTest Always
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.haltnine.voxel/Runtime/Shaders/BakedLight.hlsl"

            float4 _Spot;
            float4 _Normal;
            float _Answer;
            float _LampShare;

            float4 Vert(uint id : SV_VertexID) : SV_POSITION
            {
                return float4(id == 1 ? 3.0 : -1.0, id == 2 ? 3.0 : -1.0, 0.5, 1.0);
            }

            float4 Frag() : SV_Target
            {
                float3 lamp;
                float3 still;
                HaltBakedLayers(_Spot.xyz, _Normal.xyz, lamp, still);
                if (_Answer < 0.5)
                {
                    return float4(lamp, 1);
                }

                return _Answer < 1.5 ? float4(still, 1) : float4(HaltRoomLight(_Spot.xyz, _Normal.xyz, half3(0.5, 0.25, 0.125), _LampShare), 1);
            }
            ENDHLSL
        }
    }
}
