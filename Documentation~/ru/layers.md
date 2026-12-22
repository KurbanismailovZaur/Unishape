# Глубина, маски, изображения и текст

Метка на полу должна скрываться за стеной. Рамку выделения иногда нужно оставить видимой. Для каждого эффекта выбери этап отрисовки камеры и способ сравнения глубины.

## Этапы отрисовки

| Этап | URP | HDRP |
| --- | --- | --- |
| `BeforeTransparents` | После неба | Перед прозрачными объектами |
| `AfterTransparents` | После прозрачных объектов | Перед постобработкой |

Стандартный режим `CompareFunction.LessEqual` учитывает глубину сцены. `Always` пригодится для меток поверх объектов. Canvas в режиме Screen Space Overlay всё равно окажется выше. Для масок или сортировки интерфейса выведи результат в текстуру и покажи её через `RawImage`.

## Смешивание цветов

`Transparent` учитывает альфу и сглаживает край. `Opaque` отсекает пиксели за границей фигуры и записывает глубину. Для свечения подходит `Additive`. Режимы `Multiply` и `Screen` затемняют и осветляют изображение. Также доступны `Premultiplied` и `Subtract`. При положительной альфе `Darken` берёт минимум фона и `lerp(1, RGB, alpha)`, а `Lighten` берёт максимум фона и `RGB * alpha`. Порог может превышать единицу у HDR-цвета фигуры. У `Darken` альфа, равная нулю или меньше него, сохраняет фон, но любая положительная альфа обычного цвета может ограничить яркость HDR до 1. Для плавного затемнения яркого HDR-фона используй `Multiply` с чёрным цветом и меняй альфу.

## Круглая маска для изображения

Передай в пример переменную `texture` типа `Texture`. Прозрачный диск запишет в трафарет значение `1`. Изображение появится только в пределах диска. Нужен буфер глубины с трафаретом.

```csharp
using (Draw.Command(camera))
{
    Draw.SetStencil(1, UnityEngine.Rendering.CompareFunction.Always,
        UnityEngine.Rendering.StencilOp.Replace);
    Draw.Disc(Vector3.zero, 1, Color.clear);
    Draw.SetStencil(1, UnityEngine.Rendering.CompareFunction.Equal);
    Draw.Image(texture, Vector3.zero, Vector2.one * 2, Color.white);
}
```

В HDRP два пользовательских бита принимают идентификаторы `0–3`. Unishape переносит их в биты 6 и 7. В URP используются четыре младших бита для значений `0–15`. Выбери ненулевой идентификатор, свободный от других эффектов. Значение останется в трафарете до следующей записи или очистки буфера.

## TextMesh Pro

Установи Unity UI с TextMesh Pro и импортируй базовые ресурсы TMP. Сохрани `MarkerText.cs` и назначь `TMP_FontAsset` в инспекторе. Пример создаёт надпись один раз и поворачивает её к камере.

```csharp
using UnityEngine;
using TMPro;
using Unishape;

public sealed class MarkerText : ShapeDrawer
{
    public TMP_FontAsset Font;
    private Label _label;

    public override void OnEnable()
    {
        if (Font) _label = new Label(Font, "A1", 0.4f);
        base.OnEnable();
    }

    public override void DrawFrame(Camera camera)
    {
        if (_label == null) return;
        using (Draw.Command(camera))
            _label.DrawAt(transform.position, camera.transform.rotation);
    }

    public override void OnDisable()
    {
        base.OnDisable();
        _label?.Dispose();
        _label = null;
    }
}
```

Меняй `Value`, `Size` или `Color` до первого вызова отрисовки надписи. Для нескольких одновременных надписей создай отдельные экземпляры. `Label` отправляет на отрисовку меш и материал TMP. Оставь надпись жить до конца отрисовки камеры и вызови `Dispose` при отключении владельца.

`Draw.Image` показывает текстуру целиком. `Draw.CustomMesh(mesh, material, matrix)` использует нулевой проход переданного материала. Шейдер этого материала управляет смешиванием и глубиной. За время жизни меша и материала отвечает вызывающий код.

---

[Оглавление](README.md) · [English](../en/layers.md) · [Notion](https://mashabela.notion.site/43eb35befbee81c6a875fa9f0d99e81b) · [Далее → Производительность и тесты](performance.md)
