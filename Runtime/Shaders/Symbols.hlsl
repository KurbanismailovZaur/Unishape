#ifndef UNISHAPE_SYMBOLS
#define UNISHAPE_SYMBOLS

float DistanceBox(float2 position, float2 extent)
{
    float2 delta = abs(position) - extent;
    return length(max(delta, 0)) + min(max(delta.x, delta.y), 0);
}

float SectorCoordinate(float angle, float stepAngle)
{
    return (frac(angle / stepAngle + 0.5) - 0.5) * stepAngle;
}

// Входные координаты символов нормированы относительно описанного прямоугольника.
float SymbolDistance(float2 position, float2 size, float3 args)
{
    int symbol = (int)args.x;
    float count = max(3.0, args.y);
    float ratio = clamp(args.z, 0.03, 0.97);
    float2 p = position / size;
    float2 a = abs(p);
    float unit = min(size.x, size.y);
    float sd = length(p) - 1;
    if (symbol == 1)
    {
        float stepAngle = TWO_PI / count;
        float projection = cos(SectorCoordinate(atan2(p.x, p.y + 1e-8) - 0.5 * stepAngle, stepAngle));
        sd = projection * length(p) - cos(stepAngle * 0.5);
    }
    else if (symbol == 2)
    {
        float angle = abs(SectorCoordinate(atan2(p.x, p.y + 1e-8), TWO_PI / count));
        float2 local = float2(sin(angle), cos(angle)) * length(p);
        float2 inner = ratio * float2(sin(PI / count), cos(PI / count));
        sd = dot(local - float2(0, 1), normalize(float2(1 - inner.y, inner.x)));
    }
    else if (symbol == 3)
        sd = (a.x + a.y - 1) * 0.707107;
    else if (symbol == 4)
    {
        // Две касательные полуокружности и сходящиеся стороны.
        float2 v = float2(a.x, p.y * 0.90625 + 0.09375);
        float upper = length(v - float2(0.414214, 0.414214)) - 0.585786;
        float lower = max((v.x - v.y - 0.828427) * 0.707107, -length(v - float2(0, 0.828427)));
        sd = v.y + v.x > 0.828427 ? upper : lower;
    }
    else if (symbol == 5)
        sd = max(sd, 0.92 - length(p - float2(ratio, 0.18)));
    else if (symbol == 6)
        sd = DistanceBox(float2(min(a.x, a.y), max(a.x, a.y)), float2(ratio, 1));
    else if (symbol == 7)
        sd = length(p) - lerp(ratio, 1, 0.5 + 0.5 * cos(count * atan2(p.x, p.y + 1e-8)));
    else if (symbol == 8)
    {
        float radius = length(p);
        float angle = SectorCoordinate(atan2(p.x, p.y + 1e-8), TWO_PI / count);
        float toothWidth = (1.42 + 0.65 * saturate(1 - radius)) / count;
        float tooth = max(abs(angle) * radius - toothWidth, radius - 1);
        sd = max(min(radius - 0.73, tooth), ratio * 0.65 - radius);
    }
    else if (symbol == 9)
    {
        float exponent = 1.0 + 7.0 * ratio;
        sd = pow(a.x, exponent) + pow(a.y, exponent) - 1.0;
    }
    else if (symbol == 10)
        sd = max(abs(p.x + (a.y * 2 - 1) * (1 - ratio)) - ratio, a.y - 1);
    else if (symbol == 11)
        sd = min(DistanceBox(p + float2(0.45, 0), float2(0.55, ratio)),
            max(-p.x, p.x + a.y - 1));
    else if (symbol == 12)
        sd = max(a.x - lerp(1, ratio, 0.5 + 0.5 * p.y), a.y - 1);
    else if (symbol == 13)
        sd = max(abs(p.x - p.y * ratio) - (1 - ratio), a.y - 1);
    else if (symbol == 14)
        sd = length(float2(p.x, a.y + ratio)) - 1;
    else if (symbol == 15)
        sd = DistanceBox(position, size - unit) / unit - 1;
    return sd * unit;
}
#endif
