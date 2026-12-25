#ifndef HALT_BAKED_LIGHT_INCLUDED
#define HALT_BAKED_LIGHT_INCLUDED

// Reads the light that Blender worked out. The format is in com.haltnine.film/README.md, and
// BakedLight.cs sets everything here. Needs URP's Core.hlsl first.

TEXTURE3D(_HaltLightLamp);
TEXTURE3D(_HaltLightStill);
TEXTURE3D(_HaltLightNextStill);
float4x4 _HaltLightToBooth;
float4 _HaltLightLow;    // w is the lift
float4 _HaltLightHigh;
float4 _HaltLightCounts;
float4 _HaltLightLampColour;
float4 _HaltLightStillColour;
float _HaltLightOn;
float _HaltLightNextPart;    // how much of the next cold light is mixed in, 0 for most of the day

// Spot and normal in the booth's axes. lamp and still are the light on a white surface.
void HaltBakedLayers(float3 spot, float3 normal, out float3 lamp, out float3 still)
{
    float3 at = saturate((spot + normal * _HaltLightLow.w - _HaltLightLow.xyz) / (_HaltLightHigh.xyz - _HaltLightLow.xyz));
    at = at * (_HaltLightCounts.xyz - 1.0) + 0.5;
    float3 perTexel = 1.0 / float3(_HaltLightCounts.xy, _HaltLightCounts.z * 6.0);
    lamp = 0;
    still = 0;
    for (int axis = 0; axis < 3; axis++)
    {
        // Most voxel sides look straight along one axis, and then one look is enough.
        float share = normal[axis] * normal[axis];
        if (share > 0.0005)
        {
            float side = axis * 2 + (normal[axis] < 0.0 ? 1 : 0);
            float3 uvw = float3(at.xy, at.z + side * _HaltLightCounts.z) * perTexel;
            lamp += share * SAMPLE_TEXTURE3D_LOD(_HaltLightLamp, sampler_LinearClamp, uvw, 0).rgb;
            float3 now = SAMPLE_TEXTURE3D_LOD(_HaltLightStill, sampler_LinearClamp, uvw, 0).rgb;
            if (_HaltLightNextPart > 0.0)
            {
                now = lerp(now, SAMPLE_TEXTURE3D_LOD(_HaltLightNextStill, sampler_LinearClamp, uvw, 0).rgb, _HaltLightNextPart);
            }

            still += share * now;
        }
    }
}

// What the room sends to a surface: the baked light inside the booth, the flat room light where there
// is none and far outside, such as on the platform. lampShare is 1, or 0 for a thing that skips the
// bounced light of the lamp and keeps the cold light.
half3 HaltRoomLight(float3 positionWS, half3 normalWS, half3 flatLight, half lampShare)
{
    if (_HaltLightOn < 0.5)
    {
        return flatLight;
    }

    float3 spot = mul(_HaltLightToBooth, float4(positionWS, 1.0)).xyz;
    float3 outside = max(max(_HaltLightLow.xyz - spot, spot - _HaltLightHigh.xyz), 0.0);

    // Somebody behind the window still belongs to the booth. A metre on, nothing does.
    float inside = saturate(2.0 - 2.0 * length(outside));
    if (inside <= 0.0)
    {
        return flatLight;
    }

    float3 lamp;
    float3 still;
    HaltBakedLayers(spot, normalize(mul((float3x3)_HaltLightToBooth, normalWS)), lamp, still);
    float3 light = lamp * _HaltLightLampColour.rgb * lampShare + still * _HaltLightStillColour.rgb;
    return lerp(flatLight, light, inside);
}

#endif
