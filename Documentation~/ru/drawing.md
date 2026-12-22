# Рисование из кода

Выбери `ShapeDrawer`, когда за весь эффект должен отвечать один объект. Он может нарисовать фон индикатора, дугу и маркер. Измени одно значение и посмотри на результат в Scene View или во время игры.

## Индикатор прогресса

Сохрани скрипт как `ProgressDial.cs`. Добавь его на объект в начале координат. Оставь камеру из раздела об установке. Голубая дуга растёт по часовой стрелке от верхней точки. При `0` она исчезает, при `1` замыкается в кольцо.

```csharp
using UnityEngine;
using Unishape;

[ExecuteAlways]
public sealed class ProgressDial : ShapeDrawer
{
    [Range(0, 1)] public float Progress = 0.72f;

    public override void DrawFrame(Camera camera)
    {
        using (Draw.Command(camera))
        {
            Draw.Matrix = transform.localToWorldMatrix;
            Draw.Ring(Vector3.zero, 1, 0.14f, Color.gray);
            float top = Mathf.PI * 0.5f;
            float sweep = Mathf.PI * 2 * Progress;
            Draw.Arc(Vector3.zero, 1, 0.14f,
                top - sweep, top, ArcEndCap.Round, Color.cyan);
            Draw.Star(Vector3.zero, 0.58f, 5, 0.5f, Color.yellow);
        }
    }
}
```

## Когда записывать команды

- Unity вызывает `DrawFrame` в начале отрисовки каждой подходящей камеры. Если эффект нужен в одном окне, проверь камеру до открытия блока команд.
- По умолчанию включён `RespectCullingMask`. Камера должна видеть слой объекта. Камеры предпросмотра и отражений пропускаются.
- `Draw.Command(camera)` записывает команды для этой камеры на текущий кадр. Стандартный этап — `AfterTransparents`. На следующем кадре запиши команды снова. Работай в главном потоке.
- Если переопределяешь `OnEnable` или `OnDisable`, вызови и базовый метод. Он управляет подпиской на начало отрисовки камеры.

## Работа в локальных координатах

Первый диск в примере смещён вправо. После выхода из `MatrixScope` второй диск рисуется с исходной матрицей. Матрица восстановится и при исключении.

```csharp
using (Draw.Command(camera, DrawStage.BeforeTransparents))
{
    Draw.Matrix = transform.localToWorldMatrix;
    using (Draw.MatrixScope)
    {
        Draw.Matrix *= Matrix4x4.Translate(Vector3.right);
        Draw.Disc(Vector3.zero, 0.25f, Color.cyan);
    }
    Draw.Disc(Vector3.zero, 0.25f, Color.yellow);
}
```

Вложенный блок команд наследует текущий стиль. При выходе восстанавливаются внешняя камера, матрица, множитель цвета и настройки рисования. `Draw.Push()` и `Draw.Pop()` сохраняют и возвращают весь стиль внутри одного блока. `Draw.ResetAllDrawStates()` сбрасывает настройки, в том числе матрицу.

Внутри одного этапа команды выполняются в порядке записи. Чтобы рамка легла поверх полупрозрачной заливки, сначала запиши заливку. Смена материала, текстуры или меша начинает новую группу отрисовки.

---

[Оглавление](README.md) · [English](../en/drawing.md) · [Notion](https://mashabela.notion.site/43eb35befbee813080f2e393d749b033) · [Далее → Компоненты и инспектор](components.md)
