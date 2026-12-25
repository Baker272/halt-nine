// Cold air: a sheet that hides a little of what is behind it, more at the foot than at the top.
Shader "Halt Nine/Haze"
{
    Properties
    {
        _Foot ("Colour at the foot", Vector) = (0.077, 0.128, 0.160, 0)
        _Top ("Colour at the top", Vector) = (0.018, 0.037, 0.058, 0)
        _Cover ("Cover at the foot, at the top, and how far it moves", Vector) = (0.3, 0.08, 0.05, 0)
        _Wave ("Where its waves begin", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Foot;
                float4 _Top;
                float4 _Cover;
                float _Wave;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float high = input.uv.y;
                float along = input.uv.x * 11.0 + _Wave;
                float slow = _Time.y * 0.11;
                float wave = sin(along + slow) * 0.6 + sin(along * 2.3 - slow * 1.7 + high * 4.0) * 0.4;
                float cover = lerp(_Cover.x, _Cover.y, high) + wave * _Cover.z;
                return half4(lerp(_Foot.rgb, _Top.rgb, high), saturate(cover));
            }
            ENDHLSL
        }
    }
}
