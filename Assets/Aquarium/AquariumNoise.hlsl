#ifndef AQUARIUM_NOISE_INCLUDED
#define AQUARIUM_NOISE_INCLUDED

// Wspólne funkcje szumu i fal dla shaderów akwarium.

float AqHash1(float2 p)
{
    return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
}

float2 AqHash2(float2 p)
{
    p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
    return frac(sin(p) * 43758.5453);
}

float AqValueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(AqHash1(i), AqHash1(i + float2(1, 0)), u.x),
                lerp(AqHash1(i + float2(0, 1)), AqHash1(i + float2(1, 1)), u.x), u.y);
}

// Animowany szum komórkowy. x = odległość do najbliższego punktu (F1), y = do drugiego (F2).
float2 AqVoronoi(float2 x, float t)
{
    float2 n = floor(x);
    float2 f = frac(x);
    float f1 = 8.0;
    float f2 = 8.0;

    [unroll] for (int j = -1; j <= 1; j++)
    {
        [unroll] for (int i = -1; i <= 1; i++)
        {
            float2 g = float2(i, j);
            float2 o = AqHash2(n + g);
            o = 0.5 + 0.5 * sin(t + 6.2831853 * o);
            float2 r = g + o - f;
            float d = dot(r, r);
            if (d < f1) { f2 = f1; f1 = d; }
            else if (d < f2) { f2 = d; }
        }
    }
    return float2(sqrt(f1), sqrt(f2));
}

// Suma 3 fal sinusoidalnych. h = wysokość, d = pochodne (dh/dx, dh/dz).
static const float2 AQ_WAVE_DIRS[3] = { float2(0.958, 0.287), float2(-0.371, 0.928), float2(0.659, -0.753) };
static const float  AQ_WAVE_LEN[3]  = { 1.0, 0.63, 0.41 };
static const float  AQ_WAVE_AMP[3]  = { 1.0, 0.5, 0.3 };

void AqWaves(float2 p, float t, float amplitude, float wavelength, float speed, out float h, out float2 d)
{
    h = 0.0;
    d = 0.0;
    [unroll] for (int i = 0; i < 3; i++)
    {
        float k = 6.2831853 / (wavelength * AQ_WAVE_LEN[i]);
        float phase = k * dot(AQ_WAVE_DIRS[i], p) + t * speed * (1.0 + 0.35 * i);
        float a = amplitude * AQ_WAVE_AMP[i] / 1.8;
        h += a * sin(phase);
        d += a * k * AQ_WAVE_DIRS[i] * cos(phase);
    }
}

#endif
