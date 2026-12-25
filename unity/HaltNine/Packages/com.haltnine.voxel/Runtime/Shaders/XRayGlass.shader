Shader "Halt Nine/X-ray Glass"
{
    // Turns density into colour, as in the approved picture of the plate: black glass where nothing is
    // in the way, teal behind cloth, pale behind leather and wood, amber behind metal.
    // Every pixel of the image keeps its own colour. The grain and the
    // falling light at the rim only change how bright it is, and by far less than one step of density.
    Properties
    {
        [HideInInspector] _Image ("Density", 2D) = "black" {}
        [HideInInspector] _Dense ("Dense from", Float) = 840
        [HideInInspector] _Power ("Power", Range(0, 1)) = 1
        _Off ("Dark glass", Color) = (0.02, 0.035, 0.04, 1)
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

            // The same steps as RAMP in assets-src/hero/plate.py, in linear light. The first number is
            // the density of a whole plate, where metal begins between 840 and 900. Metal is redder here and gets
            // paler with density, because the tone curve of the game pulls it to yellow and tin has to differ from brass.
            static const int Steps = 9;
            static const float4 Ramp[Steps] =
            {
                float4(0, 0.0015, 0.0033, 0.0052),
                float4(130, 0.0052, 0.0203, 0.0273),
                float4(260, 0.0152, 0.0630, 0.0782),
                float4(480, 0.0782, 0.2384, 0.2542),
                float4(700, 0.4233, 0.6445, 0.6240),
                float4(840, 0.7231, 0.8963, 0.8714),
                float4(900, 0.8000, 0.1500, 0.0450),
                float4(1100, 0.8000, 0.1500, 0.0450),
                float4(3000, 1.0000, 0.4600, 0.3000)
            };

            half3 ColourOf(float density)
            {
                float3 colour = Ramp[0].yzw;
                for (int i = 1; i < Steps; i++)
                {
                    colour = lerp(colour, Ramp[i].yzw, saturate((density - Ramp[i - 1].x) / (Ramp[i].x - Ramp[i - 1].x)));
                }

                return colour;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                int2 voxel = clamp(int2(input.uv * _Image_TexelSize.zw), 0, int2(_Image_TexelSize.zw) - 1);
                float density = _Image.Load(int3(voxel, 0)) * 65535.0;
                float whole = density * 840.0 / _Dense;
                half metal = saturate((whole - 840.0) / 60.0);
                half3 colour = ColourOf(whole) * lerp(_Glow, _HotGlow, metal);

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
