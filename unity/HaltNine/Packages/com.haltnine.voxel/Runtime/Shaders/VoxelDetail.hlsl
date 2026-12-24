#ifndef HALT_VOXEL_DETAIL_INCLUDED
#define HALT_VOXEL_DETAIL_INCLUDED

// Very fine patterns for the materials: wood grain, weave, brushed metal, fibres, pores. A voxel side
// is divided into 4 by 4 squares, so the patterns keep to the voxel grid. They only change how bright
// a square is, by 15 parts in a hundred at most, and nothing in them is wider than one square. So nobody
// can take a pattern for a thing. They depend on the visible material and the place, on nothing else.

// The same numbers as SurfaceKind.
#define HALT_WOOD 1
#define HALT_CLOTH 2
#define HALT_METAL 3
#define HALT_PAPER 4
#define HALT_LEATHER 5
#define HALT_ROUGH 6

static const float HaltSquares = 4.0;

float _HaltSurfaceDetail;

// An even number from 0 to 1 for a square.
float HaltRoll(int3 square)
{
    uint3 n = uint3(square + 4096) * uint3(1597334677u, 3812015801u, 2798796415u);
    uint mixed = n.x ^ n.y ^ n.z;
    mixed = (mixed ^ (mixed >> 15)) * 2246822519u;
    mixed ^= mixed >> 13;
    return (mixed & 0xFFFFFFu) / 16777215.0;
}

// Streaks of about this many squares, broken at another place in every row.
float HaltStreak(int along, int across, int depth, float squares)
{
    float start = HaltRoll(int3(across, depth, 7)) * squares;
    return HaltRoll(int3(floor((along + start) / squares), across, depth)) * 2.0 - 1.0;
}

// How much brighter or darker the surface is here, as a share of its colour.
// place: U, V and depth in voxels. kind: the pattern, plus 8 when it runs along V and 16 at the end of the grain.
half HaltDetail(float3 place, uint kind)
{
    // Fades out before the squares get smaller than a pixel, where they could only flicker.
    float2 perPixel = fwidth(place.xy) * HaltSquares;
    float strength = _HaltSurfaceDetail * saturate(2.0 - 2.0 * max(perPixel.x, perPixel.y));
    uint pattern = kind & 7u;
    if (strength <= 0.0 || pattern == 0u)
    {
        return 0;
    }

    int2 square = int2(floor(place.xy * HaltSquares));
    int depth = int(round(place.z));
    bool alongV = (kind & 8u) != 0u;
    bool atEnd = (kind & 16u) != 0u;
    int along = alongV ? square.y : square.x;
    int across = alongV ? square.x : square.y;
    float roll = HaltRoll(int3(square, depth)) * 2.0 - 1.0;
    float change = 0.0;
    if (pattern == HALT_WOOD)
    {
        change = atEnd ? roll * 0.12 : HaltStreak(along, across, depth, 14.0) * 0.15 + roll * 0.03;
    }
    else if (pattern == HALT_CLOTH)
    {
        change = (((square.x + square.y) & 1) == 0 ? 0.075 : -0.075) + roll * 0.04;
    }
    else if (pattern == HALT_METAL)
    {
        change = atEnd ? roll * 0.04 : HaltStreak(along, across, depth, 30.0) * 0.1;
    }
    else if (pattern == HALT_PAPER)
    {
        change = HaltRoll(int3(floor(square.x / 3.0), square.y, depth + 31)) < 0.07 ? -0.08 : roll * 0.015;
    }
    else if (pattern == HALT_LEATHER)
    {
        change = roll > 0.6 ? -0.15 : roll * 0.03;
    }
    else if (pattern == HALT_ROUGH)
    {
        change = roll * 0.12;
    }

    return change * strength;
}

#endif
