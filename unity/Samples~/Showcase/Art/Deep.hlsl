#ifndef RUPTURE_SHOWCASE_DEEP
#define RUPTURE_SHOWCASE_DEEP

// Moves the place in the picture to where the look meets the surface below. Far off, where the whole depth is less than
// a pixel, nobody would see it: there it costs one comparison.
void ApplyPerPixelDisplacement(half3 toEye, inout float2 uv)
{
    float2 across = ddx(uv), down = ddy(uv);
    float deep = GetParallax(), pixel = sqrt(max(dot(across, across), dot(down, down)));
    float seen = saturate(deep / max(pixel, 1e-7) - 0.7);
    UNITY_BRANCH if (seen <= 0.0) return;

    float3 eye = normalize(toEye);
    // (Along the wall the way would grow without end: from there on it is held.)
    float2 way = eye.xy / max(eye.z, 0.2) * deep * seen;
    float steps = ceil(lerp(14.0, 5.0, saturate(eye.z)));
    float step = 1.0 / steps, at = 0.0, last = 0.0;
    float high = SAMPLE_TEXTURE2D_GRAD(_ParallaxMap, sampler_ParallaxMap, uv, across, down).b, before = high;
    UNITY_LOOP for (int i = 0; i < 14 && 1.0 - at > high; i++)
    {
        last = at;
        before = high;
        at += step;
        high = SAMPLE_TEXTURE2D_GRAD(_ParallaxMap, sampler_ParallaxMap, uv - way * at, across, down).b;
    }

    // Between the last two steps, where the lines of look and surface cross.
    float over = (1.0 - last) - before, under = high - (1.0 - at);
    uv -= way * lerp(last, at, saturate(over / max(over + under, 1e-5)));
}

#endif
