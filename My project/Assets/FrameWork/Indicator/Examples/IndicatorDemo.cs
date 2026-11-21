using UnityEngine;

namespace FrameWork.Examples
{
    public sealed class IndicatorDemo : MonoBehaviour
    {
        [SerializeField] private IndicatorManager[] managers;
        [SerializeField] private Transform observer;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private IndicatorTarget primary;
        [SerializeField] private IndicatorTarget secondary;
        [SerializeField] private IndicatorAction click;
        [SerializeField] private IndicatorAction hold;
        [SerializeField] private IndicatorAction automatic;
        [SerializeField] private IndicatorAction dismiss;
        [SerializeField] private IndicatorAction extra;
        [SerializeField] private Sprite icon;
        [SerializeField] private GameObject obstacle;
        [SerializeField] private BoxCollider wall3D;
        [SerializeField] private BoxCollider2D wall2D;

        private static readonly string[] Cases =
        {
            "Click / Hold / Auto", "Runtime actions", "Range / Priority",
            "Line of sight 3D", "Line of sight 2D", "Manual / Camera"
        };

        private Vector2 scroll;
        private GUIStyle instructions;
        private int currentCase;
        private int pendingCase = -1;
        private int activations;
        private string lastActivation = "-";
        private bool decorated;
        private float observerX = 0.4f;
        private IndicatorManager Manager => managers[currentCase == 3 ? 1 : currentCase == 4 ? 2 : 0];

        private void OnEnable()
        {
            click.OnActivated.AddListener(RecordClick);
            hold.Activated += Record;
            automatic.Activated += Record;
            dismiss.Activated += Record;
            extra.Activated += Record;
            secondary.Actions[0].Activated += Record;
            LoadCase(0);
        }

        private void OnDisable()
        {
            click.OnActivated.RemoveListener(RecordClick);
            hold.Activated -= Record;
            automatic.Activated -= Record;
            dismiss.Activated -= Record;
            extra.Activated -= Record;
            secondary.Actions[0].Activated -= Record;
        }

        private void RecordClick() => Record(click);

        private void Record(IndicatorAction action)
        {
            activations++;
            lastActivation = action == click ? action.DisplayText + " (UnityEvent)" : action.DisplayText + " (C# event)";
        }

        private void LoadCase(int index)
        {
            foreach (var manager in managers)
                manager.gameObject.SetActive(false);

            currentCase = index;
            activations = 0;
            lastActivation = "-";
            decorated = false;
            click.SetText("Click");
            click.SetIcon(null);
            click.SetBadge(false);
            click.SetAvailable(true);
            hold.SetAvailable(index == 0);
            automatic.SetAvailable(false);
            dismiss.SetAvailable(index == 0);
            primary.RemoveAction(extra);
            primary.SetAvailable(true);
            primary.Reopen();
            secondary.SetAvailable(index == 2);
            secondary.SetPriority(0);
            obstacle.SetActive(false);
            wall3D.isTrigger = false;
            wall2D.isTrigger = false;
            worldCamera.transform.position = new Vector3(0f, 0f, -10f);
            worldCamera.transform.rotation = Quaternion.identity;
            MoveObserver(0.4f);

            Manager.gameObject.SetActive(true);
            Manager.EnableAutomaticSelection();
        }

        private void MoveObserver(float x)
        {
            observerX = x;
            observer.position = new Vector3(x, -1.3f, 0f);
            obstacle.transform.position = Vector3.Lerp(observer.position, primary.WorldPosition, 0.5f);
            Physics.SyncTransforms();
            Physics2D.SyncTransforms();
        }

        private void Update()
        {
            if (pendingCase < 0)
                return;

            int choice = pendingCase;
            pendingCase = -1;
            LoadCase(choice);
        }

        private void OnGUI()
        {
            instructions ??= new GUIStyle(GUI.skin.label) { wordWrap = true };
            float width = Mathf.Min(340f, Screen.width * 0.43f);
            GUILayout.BeginArea(new Rect(10f, 10f, width, Screen.height - 20f), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("Indicator Playground");
            int choice = GUILayout.SelectionGrid(currentCase, Cases, 2);
            bool reset = GUILayout.Button("Reset case");
            if (choice != currentCase || reset)
                pendingCase = choice;

            switch (currentCase)
            {
                case 0:
                    GUILayout.Label("Click once. Hold for 1.5 s or release early. Enable Auto and wait 2 s. Click Dismiss, then Reopen.", instructions);
                    if (GUILayout.Button(automatic.IsAvailable ? "Disable Auto" : "Enable Auto"))
                        automatic.SetAvailable(!automatic.IsAvailable);
                    if (GUILayout.Button("Reopen target")) primary.Reopen();
                    break;
                case 1:
                    GUILayout.Label("Change the visible button, toggle action availability, or add/remove a second action.", instructions);
                    if (GUILayout.Button("Toggle text / icon / badge"))
                    {
                        decorated = !decorated;
                        click.SetText(decorated ? "Updated" : "Click");
                        click.SetIcon(decorated ? icon : null);
                        click.SetBadge(decorated);
                    }
                    if (GUILayout.Button("Toggle Click availability")) click.SetAvailable(!click.IsAvailable);
                    if (GUILayout.Button("Add extra action")) primary.AddAction(extra);
                    if (GUILayout.Button("Remove extra action")) primary.RemoveAction(extra);
                    if (GUILayout.Button("Toggle target availability")) primary.SetAvailable(!primary.IsAvailable);
                    if (GUILayout.Button("TryActivate from code") && !click.TryActivate())
                        lastActivation = "TryActivate returned false";
                    break;
                case 2:
                    GUILayout.Label("Move between A and B. Small changes near the midpoint keep selection stable. Priority wins inside range.", instructions);
                    float x = GUILayout.HorizontalSlider(observerX, -6f, 6f);
                    if (x != observerX) MoveObserver(x);
                    GUILayout.Label($"Observer X {observerX:F2}   B priority {secondary.Priority}");
                    if (GUILayout.Button("Toggle B priority")) secondary.SetPriority(secondary.Priority == 0 ? 10 : 0);
                    break;
                case 3:
                case 4:
                    GUILayout.Label("Show the wall to block selection. Set it to Trigger to let the sight ray pass.", instructions);
                    if (GUILayout.Button(obstacle.activeSelf ? "Hide wall" : "Show wall"))
                    {
                        obstacle.SetActive(!obstacle.activeSelf);
                        Physics.SyncTransforms();
                        Physics2D.SyncTransforms();
                    }
                    if (GUILayout.Button(wall3D.isTrigger ? "Use solid collider" : "Use trigger collider"))
                    {
                        wall3D.isTrigger = !wall3D.isTrigger;
                        wall2D.isTrigger = wall3D.isTrigger;
                    }
                    break;
                case 5:
                    GUILayout.Label("Move the observer out of range, then Display B. Move or turn the camera to hide the projected UI.", instructions);
                    if (GUILayout.Button("Move observer out / in")) MoveObserver(observerX < 5f ? 9f : 0.4f);
                    if (GUILayout.Button("Display B"))
                    {
                        secondary.SetAvailable(true);
                        Manager.Display(secondary);
                    }
                    if (GUILayout.Button("Hide")) Manager.Hide();
                    if (GUILayout.Button("Automatic selection"))
                    {
                        secondary.SetAvailable(false);
                        Manager.EnableAutomaticSelection();
                    }
                    if (GUILayout.Button("Pan camera offscreen / back"))
                        worldCamera.transform.position = new Vector3(worldCamera.transform.position.x == 0f ? 50f : 0f, 0f, -10f);
                    if (GUILayout.Button("Turn camera away / back"))
                        worldCamera.transform.Rotate(0f, 180f, 0f);
                    break;
            }

            var selected = Manager.CurrentTarget;
            GUILayout.Label("Selected  " + (selected != null ? selected.name : "-"));
            GUILayout.Label($"Activations  {activations}\nLast  {lastActivation}", instructions);
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            DrawMarker(primary.transform, "A", width);
            DrawMarker(secondary.transform, "B", width);
            DrawMarker(observer, "Observer", width);
            if (obstacle.activeSelf)
                DrawMarker(obstacle.transform, wall3D.isTrigger ? "Trigger" : "Wall", width);
        }

        private void DrawMarker(Transform marker, string title, float panelWidth)
        {
            Vector3 point = worldCamera.WorldToScreenPoint(marker.position + Vector3.down * 0.35f);
            if (point.z <= 0f || point.x < panelWidth + 45f || point.x > Screen.width)
                return;

            GUI.Box(new Rect(point.x - 35f, Screen.height - point.y, 70f, 22f), title);
        }
    }
}
