using UnityEngine;

namespace FrameWork
{

    [DisallowMultipleComponent]
    public sealed class TutorialPathTarget : PoolItem
    {
        [SerializeField] private Transform startAnchor;
        [SerializeField] private Transform endAnchor;
        [SerializeField] private LineRenderer line;
        [SerializeField] private float groundOffset = 0.05f;

        private Vector3 _lastStartPosition;
        private Vector3 _lastEndPosition;
        private bool _dirty = true;

        private void Awake()
        {
            if (line == null) line = GetComponent<LineRenderer>();
            if (line == null)
            {
                Debug.LogError("[TutorialPathTarget] LineRenderer is missing.", this);
                enabled = false;
                return;
            }

            line.useWorldSpace = true;
            ClearPath();
        }

        public void SetStart(Transform origin)
        {
            if (startAnchor == origin) return;
            startAnchor = origin;
            _dirty = true;
        }

        // Compatibility with existing callers.
        public void SetPlayer(Transform origin) => SetStart(origin);

        /// <summary>Draw a straight line between any two transforms.</summary>
        public void Show(Transform origin, Transform destination)
        {
            SetStart(origin);
            Show(destination);
        }

        public void Show(Transform destination)
        {
            if (endAnchor != destination)
            {
                endAnchor = destination;
                _dirty = true;
            }

            RefreshLine();
        }

        public void RequestRefresh() => _dirty = true;

        public void Hide()
        {
            endAnchor = null;
            ClearPath();
        }

        private void ClearPath()
        {
            if (line != null && line.positionCount != 0) line.positionCount = 0;
            _dirty = true;
        }

        public override void OnGet()
        {
            Hide();
            startAnchor = null;
        }

        public override void OnReturn()
        {
            Hide();
            startAnchor = null;
        }

        private void LateUpdate() => RefreshLine();

        private void RefreshLine()
        {
            if (line == null || !isActiveAndEnabled) return;
            if (startAnchor == null || endAnchor == null)
            {
                ClearPath();
                return;
            }

            Vector3 offset = Vector3.up * groundOffset;
            Vector3 start = startAnchor.position + offset;
            Vector3 end = endAnchor.position + offset;
            bool reset = _dirty || line.positionCount != 2;

            if (line.positionCount != 2) line.positionCount = 2;
            if (reset || !start.Equals(_lastStartPosition))
            {
                line.SetPosition(0, start);
                _lastStartPosition = start;
            }
            if (reset || !end.Equals(_lastEndPosition))
            {
                line.SetPosition(1, end);
                _lastEndPosition = end;
            }
            _dirty = false;
        }

        private void OnDisable() => ClearPath();
    }

}
