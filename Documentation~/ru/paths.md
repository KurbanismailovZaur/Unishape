# Линии, дуги и контуры

Короткой линии достаточно двух точек. Для маршрута, который виден много кадров подряд, создай контур один раз. От этого выбора зависит стоимость обновления.

![Концы линий, пунктир, дуга, секторы и кривая Безье в Unity](../images/Strokes.png)

## Линии и дуги

Через `Draw.LineGeometry` выбери `Flat2D` для плоскости XY, `Billboard` для отрезков, повёрнутых к камере, или `Volumetric3D` для цилиндра. При `LineEndCap.None` линия заканчивается ровным срезом в указанной точке. `Square` удлиняет плоскую линию на половину толщины, `Round` скругляет концы.

`Draw.Pie` закрашивает сектор от центра до края. `Draw.Arc` рисует дугу между двумя углами в радианах. Отсчёт начинается на положительной полуоси X и идёт в сторону положительной полуоси Y. Чтобы перейти через ноль короткой дугой, задай интервал от `350°` до `370°` и умножь оба значения на `Mathf.Deg2Rad`.

```csharp
Draw.UseDashes = true;
Draw.DashStyle = new DashStyle(0.35f, 0.15f, 0, DashType.Round);
Draw.Ring(Vector3.zero, 1.2f, 0.12f, Color.cyan);
Draw.UseDashes = false;
Draw.LineEndCaps = LineEndCap.Round;
Draw.Line(Vector3.left, Vector3.right, 0.08f, Color.white);
```

`DashStyle` принимает длину штриха, зазор, сдвиг и форму концов. На замкнутом кольце шаг подстраивается под целое число штрихов. Пунктир работает на плоских и повёрнутых к камере отрезках, ломаных, кольцах и дугах. Нулевой зазор делает кольцо сплошным.

## Единицы измерения

По умолчанию `Draw.ThicknessSpace` использует `Meters` в локальных единицах. `Pixels` задаёт толщину в пикселях камеры, `ShortSidePercent` — в процентах короткой стороны кадра. Например, `1` в кадре 800 × 1200 означает восемь пикселей. Для экранных единиц используй равномерный масштаб. В перспективе расчёт опирается на глубину в опорной точке штриха.

## Кривая Безье с повторным использованием контура

Добавь `TrailExample.cs` на пустой объект. Начало, две управляющие точки и конец задают кубическую кривую из 48 отрезков.

```csharp
using UnityEngine;
using Unishape;

public sealed class TrailExample : ShapeDrawer
{
    private PolylinePath _path;

    public override void OnEnable()
    {
        _path = new PolylinePath();
        _path.AddPoint(new Vector3(-2, 0));
        _path.BezierTo(new Vector3(-1, 2), new Vector3(1, -2),
            new Vector3(2, 0), 48);
        base.OnEnable();
    }

    public override void DrawFrame(Camera camera)
    {
        using (Draw.Command(camera))
        {
            Draw.Matrix = transform.localToWorldMatrix;
            Draw.PolylineGeometry = PolylineGeometry.Flat2D;
            Draw.PolylineJoins = PolylineJoins.Round;
            Draw.Polyline(_path, false, 0.1f, Color.cyan);
        }
    }

    public override void OnDisable()
    {
        base.OnDisable();
        _path?.Dispose();
    }
}
```

В режиме `Flat2D` меш хранится до изменения точек, замыкания или способа соединения. Для `PolylineJoins` доступны `Miter`, `Bevel` и `Round`. Ломаные с пунктиром или разворотом к камере рисуются отдельными отрезками. Для короткой кривой можно сразу вызвать `Draw.Bezier`.

## Вогнутый многоугольник

Выполни пример внутри блока команд. Контур можно освободить до того, как камера начнёт рисовать. Unishape сохранит его меш до окончания прохода.

```csharp
using var face = new PolygonPath();
face.AddPoint(new Vector3(-1, -1));
face.AddPoint(new Vector3(1, -1));
face.AddPoint(new Vector3(0, 0));
face.AddPoint(new Vector3(1, 1));
face.AddPoint(new Vector3(-1, 1));
Draw.Polygon(face, PolygonTriangulation.EarClipping, Color.cyan);
```

Используй `Convex` только для выпуклых контуров. `EarClipping` работает с простым вогнутым контуром в локальной плоскости XY. Перечисляй точки по порядку обхода, без отверстий и самопересечений. Если меняется только цвет, толщина или положение, оставь точки прежними и измени аргументы рисования.

---

[Оглавление](README.md) · [English](../en/paths.md) · [Notion](https://mashabela.notion.site/43eb35befbee81ae9438dc109c784592) · [Далее → Объёмные фигуры](solids.md)
