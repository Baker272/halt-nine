Shader "Halt Nine/X-ray Glass"
{
    // Turns density into colour: pale where nothing is in the way, deep teal behind leather and
    // cloth, amber behind metal. Every pixel of the image keeps its own colour. The grain and the
    // falling light at the rim only change how bright it is, and by far less than one step of density.
    Properties
    {
        [HideInInspector] _Image ("Density", 2D) = "black" {}
        [HideInInspector] _Dense ("Dense from", Float) = 840
        [HideInInspector] _Power ("Power", Range(0, 1)) = 1
        _Clear ("Nothing in the way", Color) = (0.72, 0.88, 0.84, 1)
        _Soft ("Cloth and paper", Color) = (0.31, 0.65, 0.64, 1)
        _Deep ("Thick leather and wood", Color) = (0.03, 0.17, 0.21, 1)
        _Amber ("Metal", Color) = (0.95, 0.4, 0.05, 1)
        _Hot ("Thick metal", Color) = (1, 0.72, 0.3, 1)
        _Off ("Dark glass", Color) = (0.05, 0.09, 0.1, 1)
        _Glow ("Glow", Range(0, 4)) = 1.15
        _HotGlow ("Glow of metal", Range(0, 6)) = 1.7
        _Grain ("Grain", Range(0, 0.2)) = 0.045
        _Rim ("Darker rim", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        Texture2D<float> _Image;
        float4 _Image_TexelSize;

        CBUFFER_START(UnityPerMaterial)
            half4 _Clear;
            half4 _Soft;
            half4 _Deep;
            half4 _Amber;
            half4 _Hot;
            half4 _Off;
            float _Dense;
            half _Power;
            half _Glow;
            half _HotGlow;
            half _Grain;
            half _Rim;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Glass"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float fog : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float Speckle(float2 cell)
            {
                float3 p = frac(float3(cell.xyx) * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            // Even steps for the eye, which sees brightness closer to its root.
            half3 Between(half3 from, half3 to, float part)
            {
                half3 root = lerp(sqrt(from), sqrt(to), saturate(part));
                return root * root;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                int2 voxel = clamp(int2(input.uv * _Image_TexelSize.zw), 0, int2(_Image_TexelSize.zw) - 1);
                float density = _Image.Load(int3(voxel, 0)) * 65535.0;
                float amount = density / _Dense;

                // The root spreads out thin things, where the eye has to tell cloth from paper.
                float depth = sqrt(amount);
                half3 colour = Between(_Clear.rgb, _Soft.rgb, depth / 0.42);
                colour = Between(colour, _Deep.rgb, (depth - 0.36) / 0.59);
                half metal = smoothstep(0.94, 1.04, amount);
                half thick = saturate((amount - 1.08) / 2.2);
                colour = lerp(colour, lerp(_Amber.rgb, _Hot.rgb, thick), metal);
                colour *= lerp(_Glow, _HotGlow, metal);

                float2 fromMiddle = input.uv * 2.0 - 1.0;
                half rim = 1.0 - _Rim * saturate(dot(fromMiddle * fromMiddle, fromMiddle * fromMiddle));
                half grain = 1.0 + _Grain * (Speckle(floor(input.uv * _Image_TexelSize.zw * 3.0)) * 2.0 - 1.0);
                colour = lerp(_Off.rgb, colour * rim * grain, _Power);
                return half4(MixFog(colour, input.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 Frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(float3(0, 0, -1));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(normalize(input.normalWS), 0);
            }
            ENDHLSL
        }
    }
}
