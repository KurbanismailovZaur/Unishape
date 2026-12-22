#ifndef UNISHAPE_VECTOR
#define UNISHAPE_VECTOR

#include "Symbols.hlsl"

TEXTURE2D(_MainTex);
SAMPLER(sampler_MainTex);
float _Mode;

UNITY_INSTANCING_BUFFER_START(ShapeInstances)
    UNITY_DEFINE_INSTANCED_PROP(float4, _USShape)
    UNITY_DEFINE_INSTANCED_PROP(float4, _USColorA)
#ifndef US_VOLUME
    UNITY_DEFINE_INSTANCED_PROP(float4, _USOptions)
    UNITY_DEFINE_INSTANCED_PROP(float4, _USOffset)
    UNITY_DEFINE_INSTANCED_PROP(float4, _USColorB)
    UNITY_DEFINE_INSTANCED_PROP(float4, _USColorC)
    UNITY_DEFINE_INSTANCED_PROP(float4, _USColorD)
#endif
UNITY_INSTANCING_BUFFER_END(ShapeInstances)
#define PARAMETER(name) UNITY_ACCESS_INSTANCED_PROP(ShapeInstances, name)

struct ShapeIn
{
    float3 position : POSITION;
    float3 normal : NORMAL;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Interpolated
{
    float4 clipPos : SV_POSITION;
    half4 primary : COLOR0;
#ifndef US_VOLUME
    float2 local : TEXCOORD0;
    nointerpolation float4 shape : TEXCOORD1;
    nointerpolation float4 opt : TEXCOORD2;
    nointerpolation float4 extra : TEXCOORD3;
    half4 secondary : COLOR1;
#endif
    UNITY_VERTEX_OUTPUT_STEREO
};

Interpolated ShapeVert(ShapeIn v)
{
    UNITY_SETUP_INSTANCE_ID(v);
    Interpolated o = (Interpolated)0;
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float4 s = PARAMETER(_USShape);
    half4 a = PARAMETER(_USColorA);
#ifdef US_VOLUME
    o.clipPos = TransformObjectToHClip(v.position * s.xyz);
    if (s.w > 0)
    {
        float3 n = TransformObjectToWorldNormal(v.normal / max(s.xyz, 1e-6));
        float light = saturate(dot(n, float3(-0.385, 0.794, -0.47)));
        a.rgb *= lerp(1, 0.42 + 0.58 * light, s.w);
    }
#else
    float4 options = PARAMETER(_USOptions);
    float4 offset = PARAMETER(_USOffset);
    half4 b = PARAMETER(_USColorB);

    int kind = (int)s.x;
    float3 pointOS = v.position;
    float2 uv = v.position.xy * 0.5 + 0.5;
    float3 worldOffset = 0;
    if (kind == 0)
    {
        o.local = pointOS.xy;
    }
    else if (kind == 11)
    {
        pointOS.xy += v.normal.xy * (s.y * 1.08);
        o.local.x = v.normal.z * 1.08;
    }
    else if (kind == 9)
    {
        float3 v0 = s.yzw;
        float3 v1 = float3(options.yz, offset.w);
        pointOS = v0 + (v1 - v0) * uv.x + (offset.xyz - v0) * uv.y;
        o.local = uv;
        kind = 5;
        s = float4(5, 1, 1, 0);
    }
    else if (kind == 10)
    {
        float2 tangent = float2(cos(options.z), sin(options.z));
        float2 extent = float2(s.y + (options.x > 0 ? s.z : 0), s.z);
        o.local = v.position.xy * (extent + 0.075 * min(extent.x, extent.y));
        pointOS = float3(offset.xy + tangent * o.local.x + float2(-tangent.y, tangent.x) * o.local.y, offset.z);
        options.yz = 0;
        s.x = 3;
    }
    else if (kind == 5 || kind == 6)
    {
        pointOS = float3(uv, 0);
        o.local = uv;
        worldOffset = offset.xyz * (uv.x * uv.y);
    }
    else
    {
        float2 extent = s.yz;
        if (kind == 3 && options.x > 0)
            extent.x += extent.y;
        float padding = min(extent.x, extent.y) * 0.075;
        if (kind == 7)
            padding = 0;
        o.local = v.position.xy * (extent + padding);
        pointOS = float3(o.local, 0) + (kind == 4 ? 0 : offset.xyz);
    }
    if (options.w == 5)
    {
        half4 c = PARAMETER(_USColorC);
        half4 d = PARAMETER(_USColorD);
        a = kind == 5 ? a + (b - a) * uv.x + (c - a) * uv.y :
            lerp(lerp(a, b, uv.x), lerp(d, c, uv.x), uv.y);
    }

    o.clipPos = TransformWorldToHClip(TransformObjectToWorld(pointOS) + worldOffset);
    o.shape = s;
    o.opt = options;
    o.extra = offset;
    o.secondary = b;
#endif
    o.primary = a;
    return o;
}

float SegmentDistance(float2 p, float2 size, float3 opt, float phase)
{
    bool roundCap = opt.x == 2;
    float2 halfExtent = float2(size.x + (opt.x == 1 ? size.y : 0), size.y);
    float sd = roundCap ? length(float2(max(0, abs(p.x) - size.x), p.y)) - size.y :
        DistanceBox(p, halfExtent);
    if (opt.z > 0)
    {
        float dash = SectorCoordinate(p.x + size.x + phase - opt.y * 0.5, opt.z);
        float mask = roundCap ? length(float2(max(0, abs(dash) - max(opt.y * 0.5 - size.y, 0)), p.y)) - size.y :
            abs(dash) - opt.y * 0.5;
        sd = max(sd, mask);
    }
    return sd;
}

float ArcDistance(float2 p, float radius, float stroke, float3 arc, float4 dash)
{
    float lineRadius = radius - stroke * 0.5;
    float band = abs(length(p) - lineRadius) - stroke * 0.5;
    if (dash.y > 0)
    {
        float angle = SectorCoordinate(atan2(p.y, p.x + 1e-8) - arc.x, TWO_PI) + arc.y;
        float phase = SectorCoordinate(angle * lineRadius + dash.z - dash.x * 0.5, dash.y);
        float mask = dash.w > 0 ? length(float2(max(0, abs(phase) - max((dash.x - stroke) * 0.5, 0)),
            length(p) - lineRadius)) - stroke * 0.5 : abs(phase) - dash.x * 0.5;
        band = max(band, mask);
    }
    // Один инициализированный результат для полного кольца, сектора и обоих типов концов дуги.
    float result = band;
    if (arc.y < PI - 1e-6)
    {
        float2 axis = float2(cos(arc.x), sin(arc.x));
        float2 q = float2(dot(p, axis), abs(dot(p, float2(-axis.y, axis.x))));
        float2 end = float2(cos(arc.y), sin(arc.y));
        float side = dot(q, float2(-end.y, end.x));
        if (stroke <= 0)
            result = max(length(q) - radius, dot(q, end) > 0 ? side : sign(side) * length(q));
        else if (arc.z > 0 && dash.y <= 0)
            result = side > 0 ? length(q - end * lineRadius) - stroke * 0.5 : band;
        else
            result = max(band, side);
    }
    return result;
}

half4 ShapeFrag(Interpolated i) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half4 ink = i.primary;
#ifndef US_VOLUME
    float2 p = i.local;
    float2 size = max(i.shape.yz, 1e-7);
    int kind = (int)i.shape.x;
    float stroke = i.shape.w;
    float sd = -1;
    if (kind == 1)
        sd = length(p) - size.x;
    else if (kind == 2)
    {
        float corner = min(min(size.x, size.y), i.opt.x);
        sd = DistanceBox(p, size - corner) - corner;
    }
    else if (kind == 3)
        sd = SegmentDistance(p, size, i.opt.xyz, i.extra.w);
    else if (kind == 4)
        sd = ArcDistance(p, size.x, stroke, i.opt.xyz, i.extra);
    else if (kind == 5)
    {
        float3 bary = float3(1 - p.x - p.y, p.x, p.y);
        sd = -min(bary.x, min(bary.y, bary.z));
        if (i.opt.x > 0)
        {
            float radius = i.opt.x / 3;
            float3 delta = max(radius - bary, 0);
            sd = length(delta) - radius;
        }
    }
    else if (kind == 7)
        ink *= SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, p / size * 0.5 + 0.5);
    else if (kind == 8)
        sd = SymbolDistance(p, size, i.opt.xyz);
    else if (kind == 11)
        sd = abs(p.x) - 1;

    if (stroke > 0 && (kind == 1 || kind == 2 || kind == 5 || kind == 8))
        sd = max(sd, -sd - stroke);
    float coverage = saturate(0.5 - sd / max(fwidth(sd), 1e-7));
    int gradient = (int)i.opt.w;
    if (gradient > 0 && gradient < 5)
    {
        // Для треугольника и четырёхугольника p задан от вершины A в диапазоне от 0 до 1.
        float2 uv = kind == 5 || kind == 6 ? p * 2 - 1 : p / size;
        if (kind == 5 && gradient >= 3)
            uv = (p * 3 - 1) * 0.4472136;
        float t = gradient == 1 ? uv.x * 0.5 + 0.5 : uv.y * 0.5 + 0.5;
        if (gradient == 3)
            t = length(uv);
        else if (gradient == 4)
            t = frac(atan2(uv.y, uv.x) / TWO_PI + 1);
        ink = lerp(ink, i.secondary, saturate(t));
    }

#ifdef US_MASK
    clip(coverage - 0.5);
#endif
    ink.a *= coverage;
#else
    const float coverage = 1;
#endif
    if (_Mode == 1)
    {
        clip(coverage - 0.5);
        ink.a = 1;
    }
    else if (_Mode == 3)
        ink.rgb = lerp(1, ink.rgb, ink.a);
    else if (_Mode == 7)
    {
        // Для Min нейтральное значение должно сохранять HDR и не мешать записи в трафарет.
        ink.rgb = ink.a <= 0 ? 65504.0h : lerp(1, ink.rgb, ink.a);
    }
    else if (_Mode == 4 || _Mode == 5 || _Mode == 8)
        ink.rgb *= ink.a;
    return ink;
}
#endif
