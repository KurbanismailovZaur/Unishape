using System.Collections.Generic;
using UnityEngine;

namespace Unishape
{
    /// <summary>Замкнутая или открытая линия. Нормали хранят смещения краёв при единичной полутолщине.</summary>
    public sealed class PolylinePath : PointPath
    {
        private readonly List<Vector3> _nodes = new();

        private static Vector2 Left(Vector3 direction) => new Vector2(-direction.y, direction.x).normalized;

        private void Bridge(int a, int b)
        {
            Triangles.Add(a);
            Triangles.Add(a + 1);
            Triangles.Add(b);
            Triangles.Add(b);
            Triangles.Add(a + 1);
            Triangles.Add(b + 1);
        }

        private void Pair(Vector3 point, Vector2 left, Vector2 right)
        {
            int index = Vertices.Count;
            Vertices.Add(point);
            Vertices.Add(point);
            Directions.Add(new Vector3(left.x, left.y, 1));
            Directions.Add(new Vector3(right.x, right.y, -1));
            if (index != 0)
                Bridge(index - 2, index);
        }

        private void Join(Vector3 point, Vector2 incoming, Vector2 outgoing, PolylineJoins joins)
        {
            float dot = Vector2.Dot(incoming, outgoing);
            Vector2 bisector = (incoming + outgoing) / Mathf.Max(0.125f, 1 + dot);
            if (dot > 0.99999f || (joins == PolylineJoins.Miter && dot > -0.875f))
            {
                Pair(point, bisector, -bisector);
                return;
            }

            float turn = incoming.x * outgoing.y - incoming.y * outgoing.x;
            float sweep = Mathf.Atan2(turn, dot);
            int steps = joins == PolylineJoins.Round ? Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(sweep) * 4)) : 1;
            for (int i = 0; i <= steps; i++)
            {
                float angle = sweep * i / steps;
                float sn = Mathf.Sin(angle), cs = Mathf.Cos(angle);
                var edge = new Vector2(cs * incoming.x - sn * incoming.y, sn * incoming.x + cs * incoming.y);
                if (turn > 0)
                    Pair(point, bisector, -edge);
                else
                    Pair(point, edge, -bisector);
            }
        }

        private protected override void Tessellate(int key)
        {
            var joins = (PolylineJoins)(key >> 1);
            _nodes.Clear();
            foreach (var point in Points)
                if (_nodes.Count == 0 || point != _nodes[_nodes.Count - 1])
                    _nodes.Add(point);

            bool closed = (key & 1) != 0;
            if (closed && _nodes.Count > 1 && _nodes[0] == _nodes[_nodes.Count - 1])
                _nodes.RemoveAt(_nodes.Count - 1);
            int n = _nodes.Count;
            if (n < 2)
                return;
            closed &= n > 2;
            for (int i = 0; i < n; i++)
            {
                Vector3 point = _nodes[i];
                Vector2 incoming = Left(point - _nodes[(i + n - 1) % n]);
                Vector2 outgoing = Left(_nodes[(i + 1) % n] - point);
                if (!closed && i == 0)
                    Pair(point, outgoing, -outgoing);
                else if (!closed && i == n - 1)
                    Pair(point, incoming, -incoming);
                else
                    Join(point, incoming, outgoing, joins);
            }
            if (closed)
                Bridge(Vertices.Count - 2, 0);
        }
    }
}
