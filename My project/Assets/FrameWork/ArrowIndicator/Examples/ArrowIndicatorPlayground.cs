using UnityEngine;

namespace FrameWork
{
    /// <summary>Play Mode examples with an isolated set of temporary world targets.</summary>
    public sealed class ArrowIndicatorPlayground : MonoBehaviour
    {
        [SerializeField] private ArrowIndicator arrows;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Sprite[] icons;

        private static readonly string[] Cases = { "8 directions", "Behind", "Cluster", "Live style" };
        private static readonly string[] Hints =
        {
            "Watch eight targets cross the screen edges.",
            "The target orbits behind the camera.",
            "Ten targets share one direction. Look for +9.",
            "Change the icon and tint without retracking."
        };
        private static readonly Color[] Palette =
        {
            new Color(.22f, .93f, .87f), new Color(1f, .73f, .29f), new Color(1f, .45f, .60f)
        };

        private readonly Transform[] targets = new Transform[10];
        private int current, count, style;
        private float elapsed;
        private bool alternate, paused, collapsed;
        private GUIStyle title, hint, button;

        private void OnEnable()
        {
            if (!arrows || !worldCamera)
            {
                Debug.LogError("Assign ArrowIndicator and World Camera to the playground.", this);
                enabled = false;
                return;
            }
            arrows.WorldCamera = worldCamera;
            for (int i = 0; i < targets.Length; ++i)
            {
                if (targets[i]) continue;
                targets[i] = new GameObject("Waypoint " + (i + 1)).transform;
                targets[i].SetParent(transform, false);
            }
            SelectCase(0);
        }

        private void OnDisable()
        {
            if (!arrows) return;
            for (int i = 0; i < count; ++i)
                if (targets[i]) arrows.Untrack(targets[i]);
            count = 0;
        }

        private void OnDestroy()
        {
            foreach (var target in targets)
                if (target) Destroy(target.gameObject);
        }

        private Sprite Icon(int i) => icons == null || icons.Length == 0 ? null : icons[i % icons.Length];

        private void SelectCase(int index)
        {
            for (int i = 0; i < count; ++i) arrows.Untrack(targets[i]);
            current = index;
            style = 0;
            elapsed = 0f;
            paused = alternate = false;
            count = index == 0 ? 8 : index == 2 ? 10 : 1;
            PositionTargets();
            for (int i = 0; i < count; ++i)
                arrows.Track(targets[i], Icon(i), Palette[i % Palette.Length]);
        }

        private void Update()
        {
            if (!paused) elapsed += Time.unscaledDeltaTime;
            PositionTargets();
        }

        private void PositionTargets()
        {
            for (int i = 0; i < count; ++i)
            {
                float depth = 12f + 3f * i;
                float angle = i * Mathf.PI / 4f;
                float radius = .58f + .21f * Mathf.Cos(elapsed * 1.2f);
                if (current == 1)
                {
                    angle = elapsed * .8f;
                    depth = alternate ? 12f : -12f;
                    radius = alternate ? .37f : -.37f;
                }
                else if (current == 2)
                {
                    angle = alternate ? i * Mathf.PI / 5f : .28f;
                    radius = .85f;
                }
                else if (current == 3)
                {
                    angle = .68f;
                    radius = .44f;
                }

                targets[i].position = worldCamera.ViewportToWorldPoint(new Vector3(
                    .5f + Mathf.Cos(angle) * radius, .5f + Mathf.Sin(angle) * radius, depth));
            }
        }

        private void OnGUI()
        {
            if (!arrows) return;
            title ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 17, alignment = TextAnchor.MiddleCenter };
            hint ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 14 };
            button ??= new GUIStyle(GUI.skin.button) { fontSize = 13 };
            Rect safe = Screen.safeArea;
            float scale = Mathf.Min(Mathf.Min(safe.width / 490f, safe.height / 360f), 1.7f);
            if (scale <= 0) return;
            Matrix4x4 previous = GUI.matrix;
            Color original = GUI.color;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.center.x, Screen.height - safe.center.y, 0),
                Quaternion.identity, Vector3.one * scale);
            if (collapsed)
            {
                if (GUI.Button(new Rect(-58, -16, 116, 32), "Show controls", button)) collapsed = false;
            }
            else DrawPanel();
            GUI.color = original;
            GUI.matrix = previous;
        }

        private void DrawPanel()
        {
            GUI.BeginGroup(new Rect(-202, -90, 404, 180));
            GUI.color = new Color(.055f, .13f, .21f, .98f);
            GUI.DrawTexture(new Rect(0, 0, 404, 180), Texture2D.whiteTexture);
            GUI.color = Palette[0];
            GUI.DrawTexture(new Rect(0, 0, 404, 3), Texture2D.whiteTexture);
            GUI.Label(new Rect(12, 9, 380, 26), "ARROW INDICATOR    /    " + arrows.Count + " TRACKED", title);
            for (int i = 0; i < Cases.Length; ++i)
            {
                GUI.color = i == current ? Palette[0] : Color.white;
                if (GUI.Button(new Rect(12 + i * 96, 43, 92, 34), Cases[i], button)) SelectCase(i);
            }

            GUI.color = Color.white;
            string message = alternate && current == 1 ? "The target is now in front of the camera."
                : alternate && current == 2 ? "Ten separate directions. Group to merge again." : Hints[current];
            GUI.Label(new Rect(6, 83, 392, 28), message, hint);
            string action = current == 0 ? (paused ? "Resume" : "Pause")
                : current == 1 ? (alternate ? "Move behind" : "Move in front")
                : current == 2 ? (alternate ? "Group" : "Spread out") : "Next icon + tint";
            GUI.color = Palette[1];
            if (GUI.Button(new Rect(12, 125, 154, 38), action, button))
            {
                if (current == 0) paused = !paused;
                else if (current == 3)
                {
                    ++style;
                    arrows.SetStyle(targets[0], Icon(style), Palette[style % Palette.Length]);
                }
                else alternate = !alternate;
            }
            GUI.color = Color.white;
            if (GUI.Button(new Rect(172, 125, 107, 38), "Reset case", button)) SelectCase(current);
            if (GUI.Button(new Rect(285, 125, 107, 38), "Hide panel", button)) collapsed = true;
            GUI.EndGroup();
        }
    }
}
