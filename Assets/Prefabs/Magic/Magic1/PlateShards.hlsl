#ifndef GP_PLATE_SHARDS
#define GP_PLATE_SHARDS

// Nearest jittered site on a skew lattice. Jitter stays below 1/8 cell
// so sites outside the surrounding four cannot be closer.
float2 PlateCellEdge(float2 pos, float cells, float seed, out float2 relative, out float edge)
{
    float2 g = float2(pos.x + 0.31 * pos.y, pos.y) * cells;
    float2 baseId = floor(g);
    float2 chosen = 0;
    float nearest = 10.0, second = 10.0;
    relative = 0;
    [unroll] for (int n = 0; n < 4; ++n)
    {
        float2 id = baseId + float2(n == 1 || n == 3 ? 1 : 0, n >= 2 ? 1 : 0);
        float3 q = frac((id.xyx + seed) * float3(0.1031, 0.1030, 0.0973));
        q += dot(q, q.yzx + 33.33);
        float2 delta = g - id - (frac((q.xx + q.yz) * q.zy) - 0.5) * 0.23;
        float dist = dot(delta, delta);
        second = min(second, max(nearest, dist));
        if (dist < nearest) { nearest = dist; chosen = id; relative = delta; }
    }
    edge = 0.5 * (second - nearest);
    return chosen;
}

float2 PlateCell(float2 pos, float cells, float seed, out float2 relative)
{
    float edge;
    return PlateCellEdge(pos, cells, seed, relative, edge);
}

// Each cell keeps one direction and one fracture stage for the full cycle.
float2 PlateBreakKey(float2 id, float beat)
{
    float3 q = frac(float3(id, beat) * float3(0.1031, 0.11369, 0.13787));
    q += dot(q, q.yzx + 19.19);
    return frac((q.xx + q.yz) * q.zy);
}

void GlitchUV_float(float2 uv, float cycle, float hSize, float wSize, out float2 result, out float activity)
{
    result = uv;
    activity = 0.0;
    float phase = frac(cycle);
    float beat = floor(cycle) + 13.0;
    float2 invSize = rcp(max(float2(hSize, wSize), 0.001));
    float d = dot(abs(uv - 0.5), invSize);
    if (phase < 0.09 || phase >= 0.995 || d < 0.13 || d > 0.67) return;

    const float crackSteps = 4.0;
    bool impact = phase >= 0.80;
    float stage = min(crackSteps, 1.0 + floor((phase - 0.09) * (crackSteps / 0.71)));
    float u = saturate((phase - 0.80) / 0.195);
    float separation = impact ? 1.5 * (1.0 - smoothstep(0.025, 1.0, u)) : 0.075 + 0.078 * stage;
    float2 torn = uv;
    if (impact)
    {
        // Tear opposite sides of the frame at impact, then slide the cuts closed.
        // Four short, uneven spatial jolts, then a continuous return.
        float tick = step(0.047, u) + step(0.086, u) + step(0.153, u) + step(0.207, u);
        float h = frac(beat * 0.75488 + tick * 0.381966);
        float side = frac(beat * 0.75488) < 0.5 ? -1.0 : 1.0;
        float direction = side * (1.0 - 2.0 * fmod(tick, 2.0));
        float row = (uv.y - 0.5) * side;
        float wide = 1.0 - step(0.028, abs(row - (0.15 + 0.044 * h)));
        float thin = 1.0 - step(0.014, abs(row + (0.104 + 0.036 * h)));
        float tear = 1.0 - smoothstep(0.065, 0.53, u);
        float shake = 1.0 - smoothstep(0.10, 0.30, u);
        torn.x -= direction * ((0.092 * wide - 0.068 * thin) * tear + 0.009 * shake);
        torn.y -= (h - 0.5) * 0.012 * shake;
    }
    else if (abs(d - 0.400) > 0.051 + 0.075 * separation) return;

    // Inverse-map rigid fragments. An uncovered pixel is a real gap, not a fading edge.
    [unroll] for (int k = 0; k < 7; ++k)
    {
        float2 src = torn;
        if (k > 0)
        {
            float a = (k - 1) * 1.04719755 + beat * 2.4 + 0.37;
            float weight = frac(beat * 0.427 + k * 0.618034);
            src -= float2(cos(a), sin(a)) * separation * lerp(0.024, 0.042, weight);
        }
        // Reserve UV space at the tips for the opposing tear.
        float room = 0.049 + abs(src.y - 0.5) * invSize.y;
        src.x = uv.x + clamp(src.x - uv.x, -room, room);
        float dist = dot(abs(src - 0.5), invSize);
        if (dist < 0.350 || dist > 0.45) continue;
        float2 delta;
        float2 id = PlateCell(src - 0.5, 20.0, 2.0, delta);
        float2 key = PlateBreakKey(id, beat);
        float threshold = impact ? 0.94 : 0.18 * stage;
        float group = key.x < threshold ? floor(key.y * 6.0) + 1.0 : 0.0;
        if (group == k)
        {
            result = src;
            return;
        }
    }
    activity = 1.0;
}

void GlitchUV_half(half2 uv, half cycle, half hSize, half wSize, out half2 result, out half activity)
{
    float2 coord;
    float amount;
    GlitchUV_float(uv, cycle, hSize, wSize, coord, amount);
    result = coord;
    activity = amount;
}
#endif
