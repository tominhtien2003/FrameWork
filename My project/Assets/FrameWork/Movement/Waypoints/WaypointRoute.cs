using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    [AddComponentMenu("FrameWork/Movement/Waypoint Route")]
    [DisallowMultipleComponent]
    public sealed class WaypointRoute : MonoBehaviour
    {
        [Serializable]
        public struct Waypoint
        {
            [Tooltip("Điểm neo trong scene. Follower lấy vị trí world khi gửi lệnh tới điểm này.")]
            [SerializeField] private Transform anchor;

            [Tooltip("Số giây chờ tại điểm này trước khi đi tiếp.")]
            [SerializeField, Min(0f)] private float waitSeconds;

            public Waypoint(Transform anchor, float waitSeconds = 0f)
            {
                this.anchor = anchor;
                this.waitSeconds = waitSeconds;
            }

            public Transform Anchor => anchor;
            public float WaitSeconds => waitSeconds > 0f && !float.IsInfinity(waitSeconds) ? waitSeconds : 0f;
        }

        [Tooltip("Danh sách waypoint theo thứ tự. Có thể thu thập các object con bằng menu của component.")]
        [SerializeField] private List<Waypoint> waypoints = new List<Waypoint>();

        public int Count => waypoints.Count;
        internal uint Revision { get; private set; }

        public bool TryGetWaypoint(int index, out Waypoint waypoint)
        {
            if ((uint)index < (uint)waypoints.Count)
            {
                waypoint = waypoints[index];
                if (waypoint.Anchor != null) return true;
            }

            waypoint = default;
            return false;
        }

        /// <summary>Returns the closest valid waypoint, or -1 if none is available.</summary>
        public int GetNearestWaypointIndex(Vector3 position)
        {
            int nearest = -1;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < waypoints.Count; i++)
            {
                if (!TryGetWaypoint(i, out Waypoint waypoint)) continue;
                float distance = (waypoint.Anchor.position - position).sqrMagnitude;
                if (!(distance < bestDistance)) continue;
                bestDistance = distance;
                nearest = i;
            }
            return nearest;
        }

        /// <summary>Adds a waypoint and returns its index. Returns -1 for a missing anchor.</summary>
        public int AddWaypoint(Transform anchor, float waitSeconds = 0f)
        {
            if (anchor == null) return -1;
            int index = waypoints.Count;
            waypoints.Add(new Waypoint(anchor, waitSeconds));
            Revision++;
            return index;
        }

        public bool SetWaypoint(int index, Transform anchor, float waitSeconds = 0f)
        {
            if (anchor == null || (uint)index >= (uint)waypoints.Count) return false;
            waypoints[index] = new Waypoint(anchor, waitSeconds);
            Revision++;
            return true;
        }

        public bool RemoveWaypointAt(int index)
        {
            if ((uint)index >= (uint)waypoints.Count) return false;
            waypoints.RemoveAt(index);
            Revision++;
            return true;
        }

        public void Clear()
        {
            if (waypoints.Count == 0) return;
            waypoints.Clear();
            Revision++;
        }

        [ContextMenu("Lấy waypoint từ object con (đặt lại thời gian chờ)")]
        private void CollectChildren()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.Undo.RecordObject(this, "Collect waypoints");
#endif
            Transform root = transform;
            int count = root.childCount;
            waypoints.Clear();
            if (waypoints.Capacity < count) waypoints.Capacity = count;
            for (int i = 0; i < count; i++) waypoints.Add(new Waypoint(root.GetChild(i)));
            Revision++;
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(this);
#endif
        }

#if UNITY_EDITOR
        private void OnValidate() => Revision++;

        private void OnDrawGizmosSelected()
        {
            Color previousColor = Gizmos.color;
            Gizmos.color = Color.cyan;
            Vector3 previous = default;
            bool hasPrevious = false;
            for (int i = 0; i < waypoints.Count; i++)
            {
                if (!TryGetWaypoint(i, out Waypoint waypoint)) continue;
                Vector3 position = waypoint.Anchor.position;
                if (hasPrevious) Gizmos.DrawLine(previous, position);
                Gizmos.DrawWireSphere(position, 0.15f);
                UnityEditor.Handles.Label(position, i.ToString());
                previous = position;
                hasPrevious = true;
            }
            Gizmos.color = previousColor;
        }
#endif
    }
}
