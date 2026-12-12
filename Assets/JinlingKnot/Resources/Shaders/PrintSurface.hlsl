#ifndef JINLING_PRINT_SURFACE_INCLUDED
#define JINLING_PRINT_SURFACE_INCLUDED

// The same integer raster cell drives all surfaces. No temporal jitter or extra blit.
float PrintHash(float2 cell)
{
    float3 p = frac(cell.xyx * float3(.1031, .1030, .0973));
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

half3 PrintInk(half3 ink, float2 pixel, half strength)
{
    half fine = PrintHash(floor(pixel)) - .5h;
    half coarse = PrintHash(floor(pixel / 3.0)) - .5h;
    return saturate(ink + (fine + .36h * coarse) * strength);
}

#endif
