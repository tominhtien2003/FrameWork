using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork.Editor
{
    /// <summary>Tạo các cặp điểm để vẽ wireframe; trả về false khi chỉ có khung bounds thay thế.</summary>
    internal static class ColliderWireGeometry
    {
        internal const int SegmentLimit = 2048;

        internal static bool Build(Component component, List<Vector3> lines, Dictionary<Mesh, Vector3[]> meshCache)
        {
            lines.Clear();
            if (component == null) return false;
            var transform = component.transform;
            var scale = Abs(transform.lossyScale);
            if (component is BoxCollider box)
            {
                Box(lines, Matrix4x4.TRS(transform.TransformPoint(box.center), transform.rotation, Vector3.Scale(box.size, scale)), Vector3.zero, Vector3.one);
                return true;
            }
            if (component is SphereCollider sphere)
            {
                Vector3 center = transform.TransformPoint(sphere.center);
                float radius = sphere.radius * Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
                Circle(lines, center, Vector3.right, Vector3.up, radius);
                Circle(lines, center, Vector3.right, Vector3.forward, radius);
                Circle(lines, center, Vector3.up, Vector3.forward, radius);
                return true;
            }
            if (component is CapsuleCollider capsule)
            {
                int direction = capsule.direction;
                Vector3 axis = transform.rotation * (direction == 0 ? Vector3.right : direction == 1 ? Vector3.up : Vector3.forward);
                float along = direction == 0 ? scale.x : direction == 1 ? scale.y : scale.z;
                float across = direction == 0 ? Mathf.Max(scale.y, scale.z) : direction == 1 ? Mathf.Max(scale.x, scale.z) : Mathf.Max(scale.x, scale.y);
                Capsule(lines, transform.TransformPoint(capsule.center), axis, capsule.radius * across, capsule.height * along);
                return true;
            }
            if (component is MeshCollider meshCollider)
            {
                var mesh = meshCollider.sharedMesh;
                if (mesh == null) return false;
                // Convex collider dùng convex hull của PhysX, không phải bề mặt mesh nguồn.
                if (!meshCollider.convex && MeshLines(mesh, meshCache, out var localLines))
                {
                    foreach (var point in localLines) lines.Add(transform.TransformPoint(point));
                    return true;
                }
                Box(lines, transform.localToWorldMatrix, mesh.bounds.center, mesh.bounds.size);
                return false;
            }
            if (component is TerrainCollider terrain && terrain.terrainData != null)
            {
                var size = terrain.terrainData.size;
                Box(lines, transform.localToWorldMatrix, size * 0.5f, size);
                return false;
            }
            if (component is BoxCollider2D box2D)
            {
                var half = box2D.size * 0.5f;
                Path(lines, transform, box2D.offset, new[] { new Vector2(-half.x, -half.y), new Vector2(half.x, -half.y),
                    new Vector2(half.x, half.y), new Vector2(-half.x, half.y) }, true);
                return box2D.edgeRadius == 0;
            }
            if (component is CircleCollider2D circle2D)
            {
                Circle(lines, transform.TransformPoint(circle2D.offset), Vector3.right, Vector3.up,
                    circle2D.radius * Mathf.Max(scale.x, scale.y));
                return true;
            }
            if (component is CapsuleCollider2D capsule2D)
            {
                bool vertical = capsule2D.direction == CapsuleDirection2D.Vertical;
                float radius = (vertical ? capsule2D.size.x : capsule2D.size.y) * 0.5f;
                float half = Mathf.Max(0, (vertical ? capsule2D.size.y : capsule2D.size.x) * 0.5f - radius);
                var points = new List<Vector2>();
                for (int index = 0; index <= 16; index++)
                {
                    float angle = index * Mathf.PI / 16;
                    var point = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius + half);
                    points.Add(vertical ? point : new Vector2(point.y, point.x));
                }
                for (int index = 0; index <= 16; index++)
                {
                    float angle = Mathf.PI + index * Mathf.PI / 16;
                    var point = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius - half);
                    points.Add(vertical ? point : new Vector2(point.y, point.x));
                }
                Path(lines, transform, capsule2D.offset, points, true);
                return Mathf.Approximately(scale.x, scale.y);
            }
            if (component is PolygonCollider2D polygon)
            {
                if (polygon.GetTotalPointCount() > SegmentLimit) return Bounds(component, lines);
                for (int index = 0; index < polygon.pathCount; index++) Path(lines, transform, polygon.offset, polygon.GetPath(index), true);
                return true;
            }
            if (component is EdgeCollider2D edge)
            {
                if (edge.pointCount > SegmentLimit) return Bounds(component, lines);
                Path(lines, transform, edge.offset, edge.points, false);
                return edge.edgeRadius == 0;
            }
            return Bounds(component, lines);
        }

        private static bool Bounds(Component component, List<Vector3> lines)
        {
            var bounds = component is Collider collider ? collider.bounds : component is Collider2D collider2D ? collider2D.bounds : new Bounds();
            if (bounds.size.sqrMagnitude > 0) Box(lines, Matrix4x4.identity, bounds.center, bounds.size);
            return false;
        }

        internal static Vector3 Abs(Vector3 value) => new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));

        private static void Box(List<Vector3> lines, Matrix4x4 matrix, Vector3 center, Vector3 size)
        {
            for (int axis = 0; axis < 3; axis++)
                for (int first = -1; first <= 1; first += 2)
                    for (int second = -1; second <= 1; second += 2)
                    {
                        var start = new Vector3();
                        start[axis] = -0.5f;
                        start[(axis + 1) % 3] = first * 0.5f;
                        start[(axis + 2) % 3] = second * 0.5f;
                        var end = start; end[axis] = 0.5f;
                        lines.Add(matrix.MultiplyPoint3x4(center + Vector3.Scale(start, size)));
                        lines.Add(matrix.MultiplyPoint3x4(center + Vector3.Scale(end, size)));
                    }
        }

        private static void Circle(List<Vector3> lines, Vector3 center, Vector3 first, Vector3 second, float radius)
        {
            for (int index = 0; index < 32; index++)
            {
                float a = index * Mathf.PI * 2 / 32;
                float b = (index + 1) * Mathf.PI * 2 / 32;
                lines.Add(center + radius * (first * Mathf.Cos(a) + second * Mathf.Sin(a)));
                lines.Add(center + radius * (first * Mathf.Cos(b) + second * Mathf.Sin(b)));
            }
        }

        private static void Capsule(List<Vector3> lines, Vector3 center, Vector3 axis, float radius, float height)
        {
            float half = Mathf.Max(0, height * 0.5f - radius);
            Vector3 first = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 second = Vector3.Cross(axis, first).normalized;
            var top = center + axis * half;
            var bottom = center - axis * half;
            Circle(lines, top, first, second, radius);
            Circle(lines, bottom, first, second, radius);
            foreach (var side in new[] { first, -first, second, -second })
            {
                lines.Add(top + side * radius); lines.Add(bottom + side * radius);
                for (int index = 0; index < 8; index++)
                {
                    float a = index * Mathf.PI * 0.5f / 8;
                    float b = (index + 1) * Mathf.PI * 0.5f / 8;
                    lines.Add(top + radius * (side * Mathf.Cos(a) + axis * Mathf.Sin(a)));
                    lines.Add(top + radius * (side * Mathf.Cos(b) + axis * Mathf.Sin(b)));
                    lines.Add(bottom + radius * (side * Mathf.Cos(a) - axis * Mathf.Sin(a)));
                    lines.Add(bottom + radius * (side * Mathf.Cos(b) - axis * Mathf.Sin(b)));
                }
            }
        }

        private static void Path(List<Vector3> lines, Transform transform, Vector2 offset, IList<Vector2> points, bool closed)
        {
            for (int index = 0; index < points.Count - (closed ? 0 : 1); index++)
            {
                lines.Add(transform.TransformPoint(points[index] + offset));
                lines.Add(transform.TransformPoint(points[(index + 1) % points.Count] + offset));
            }
        }

        private static bool MeshLines(Mesh mesh, Dictionary<Mesh, Vector3[]> cache, out Vector3[] lines)
        {
            if (cache.TryGetValue(mesh, out lines)) return lines != null;
            lines = null;
            long indices = 0;
            for (int sub = 0; sub < mesh.subMeshCount; sub++) indices += mesh.GetIndexCount(sub);
            if (!mesh.isReadable || indices > SegmentLimit) { cache[mesh] = null; return false; }
            try
            {
                var vertices = mesh.vertices;
                var triangles = mesh.triangles;
                var edges = new List<Vector3>();
                for (int index = 0; index + 2 < triangles.Length; index += 3)
                    for (int side = 0; side < 3; side++)
                    {
                        edges.Add(vertices[triangles[index + side]]);
                        edges.Add(vertices[triangles[index + (side + 1) % 3]]);
                    }
                lines = edges.ToArray(); cache[mesh] = lines; return true;
            }
            catch (Exception) { cache[mesh] = null; return false; }
        }
    }
}
