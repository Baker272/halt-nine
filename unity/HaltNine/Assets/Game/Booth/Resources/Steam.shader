// Steam of the engine: blocks of air that are thick in the middle of a puff and torn at its edge.
Shader "Halt Nine/Steam"
{
    Properties
    {
        _Low ("Colour at the foot", Vector) = (0.21, 0.235, 0.25, 0)
        _High ("Colour at the top", Vector) = (0.11, 0.145, 0.17, 0)
        _Cover ("How much it hides", Range(0, 1)) = 0.62
        _Blocks ("Blocks across one puff", Float) = 15
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-5" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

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
                float4 _Low;
                float4 _High;
                float _Cover;
                float _Blocks;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                // Across, up, how much of its life is over, and a number of its own.
                float4 puff : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 puff : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.puff = input.puff;
                return output;
            }

            float Chance(float2 at)
            {
                float3 mixed = frac(at.xyx * 0.1031);
                mixed += dot(mixed, mixed.yzx + 33.33);
                return frac((mixed.x + mixed.y) * mixed.z);
            }

            float Cloud(float2 at)
            {
                float2 whole = floor(at);
                float2 part = at - whole;
                part = part * part * (3.0 - 2.0 * part);
                float low = lerp(Chance(whole), Chance(whole + float2(1, 0)), part.x);
                float high = lerp(Chance(whole + float2(0, 1)), Chance(whole + float2(1, 1)), part.x);
                return lerp(low, high, part.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 block = (floor(input.puff.xy * _Blocks) + 0.5) / _Blocks;
                float gone = input.puff.z;
                float2 middle = block * 2.0 - 1.0;
                float2 at = block * 3.2 + float2(input.puff.w * 17.0, input.puff.w * 31.0 - gone * 1.6);
                float torn = Cloud(at) * 0.65 + Cloud(at * 2.3) * 0.35;
                float thick = saturate((1.0 - dot(middle, middle)) * 1.5 - torn * (0.75 + gone * 0.6));
                thick = floor(thick * 6.0 + 0.5) / 6.0;
                float shown = smoothstep(0.0, 0.14, gone) * (1.0 - gone) * (1.0 - gone * 0.4);
                return half4(lerp(_Low.rgb, _High.rgb, block.y), saturate(thick * shown * _Cover));
            }
            ENDHLSL
        }
    }
}
