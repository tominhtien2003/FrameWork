using System.Collections.Generic;
using UnityEngine;

namespace FrameWork.Examples
{
    public sealed class ObjectPlacementPlayground : MonoBehaviour
    {
        private static readonly Vector2Int Small = Vector2Int.one;
        private static readonly Vector2Int Wide = new Vector2Int(2, 1);
        private static readonly Vector2Int Large = new Vector2Int(2, 2);
        private static readonly Vector2Int[] Blocked = { new Vector2Int(2, 3), new Vector2Int(2, 4), new Vector2Int(5, 5) };

        private readonly List<PlacementObject> placed = new List<PlacementObject>(64);
        private Camera worldCamera;
        private PlacementController controller;
        private PlacementObject small;
        private PlacementObject wide;
        private PlacementObject large;
        private Material floorMaterial;
        private Material blockedMaterial;
        private Material previewMaterial;
        private Material pieceMaterial;

        // Dựng lưới, camera và mẫu vật thể một lần khi vào Play Mode để scene mở là thử được.
        private void Awake()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Unlit/Color");

            floorMaterial = MakeMaterial(shader, new Color(0.19f, 0.26f, 0.34f));
            blockedMaterial = MakeMaterial(shader, new Color(0.5f, 0.26f, 0.24f));
            previewMaterial = MakeMaterial(shader, Color.white);
            pieceMaterial = MakeMaterial(shader, new Color(0.35f, 0.63f, 0.95f));

            worldCamera = new GameObject("Placement Camera").AddComponent<Camera>();
            worldCamera.transform.SetParent(transform);
            worldCamera.transform.SetPositionAndRotation(new Vector3(4f, 13f, -4f), Quaternion.Euler(58f, 0f, 0f));
            worldCamera.orthographic = true;
            worldCamera.clearFlags = CameraClearFlags.SolidColor;
            worldCamera.backgroundColor = new Color(0.08f, 0.11f, 0.15f);

            var grid = new GameObject("Grid").AddComponent<PlacementGrid>();
            grid.transform.SetParent(transform, false);
            foreach (var cell in Blocked)
                grid.Board.TrySetBlocked(cell, true);

            for (int row = 0; row < grid.Board.Height; row++)
            {
                for (int column = 0; column < grid.Board.Width; column++)
                {
                    var cell = new Vector2Int(column, row);
                    bool blocked = grid.Board.Check(cell, Small) == PlacementStatus.Blocked;
                    var tile = CreateCube("Tile", blocked ? blockedMaterial : floorMaterial);
                    tile.transform.position = grid.GetCenter(cell, Small) - new Vector3(0f, 0.055f, 0f);
                    tile.transform.localScale = new Vector3(0.95f, 0.1f, 0.95f);
                }
            }

            var preview = CreateCube("Preview", previewMaterial).AddComponent<PlacementPreview>();
            small = CreatePiece("1 x 1", Small);
            wide = CreatePiece("2 x 1", Wide);
            large = CreatePiece("2 x 2", Large);
            controller = gameObject.AddComponent<PlacementController>();
            controller.Configure(grid, preview, transform);
            controller.Begin(Small, small);
        }

        private PlacementObject CreatePiece(string name, Vector2Int size)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            // Mẫu dùng để nhân bản. Chỉ các bản được đặt mới xuất hiện trong scene.
            root.SetActive(false);
            var model = CreateCube("Model", pieceMaterial);
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            model.transform.localScale = new Vector3(size.x - 0.17f, 0.44f, size.y - 0.17f);
            return root.AddComponent<PlacementObject>();
        }

        private GameObject CreateCube(string name, Material material)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(transform, false);
            var collider = cube.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            cube.GetComponent<Renderer>().sharedMaterial = material;
            return cube;
        }

        private static Material MakeMaterial(Shader shader, Color color)
        {
            var material = new Material(shader);
            material.color = color;
            return material;
        }

        private void Update()
        {
            worldCamera.orthographicSize = Mathf.Max(6.3f, 5f / worldCamera.aspect);
            if (Input.GetKeyDown(KeyCode.R))
                controller.Rotate();
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
                controller.Cancel();
            if (Input.GetKeyDown(KeyCode.Backspace))
                UndoLast();

            var pointer = Input.mousePosition;
            // Thanh điều khiển dùng vùng trên cùng. Click vào nút không đặt vật thể xuống lưới.
            if (pointer.y >= Screen.height - 100f)
            {
                controller.ClearAim();
                return;
            }

            controller.Aim(worldCamera.ScreenPointToRay(pointer));
            if (Input.GetMouseButtonDown(0) && controller.TryPlace(out var item))
                placed.Add(item);
        }

        private void OnGUI()
        {
            GUI.Box(new Rect(8f, 8f, Mathf.Min(610f, Screen.width - 16f), 90f), GUIContent.none);
            GUI.Label(new Rect(20f, 12f, 600f, 22f), "Object Placement | Click to place, R to rotate, Esc to cancel");
            if (GUI.Button(new Rect(20f, 39f, 62f, 25f), "1 x 1")) controller.Begin(Small, small);
            if (GUI.Button(new Rect(86f, 39f, 62f, 25f), "2 x 1")) controller.Begin(Wide, wide);
            if (GUI.Button(new Rect(152f, 39f, 62f, 25f), "2 x 2")) controller.Begin(Large, large);
            if (GUI.Button(new Rect(222f, 39f, 68f, 25f), "Rotate")) controller.Rotate();
            if (GUI.Button(new Rect(294f, 39f, 68f, 25f), "Cancel")) controller.Cancel();
            if (GUI.Button(new Rect(366f, 39f, 84f, 25f), "Undo last")) UndoLast();
            if (GUI.Button(new Rect(454f, 39f, 68f, 25f), "Reset")) ResetBoard();

            string status = controller.Status switch
            {
                PlacementStatus.Available => "Available",
                PlacementStatus.Occupied => "Occupied",
                PlacementStatus.Blocked => "Blocked cell",
                PlacementStatus.OutsideBoard => "Outside board",
                _ => controller.IsPlacing ? "Aim at the grid" : "Select a piece"
            };
            GUI.Label(new Rect(20f, 69f, 320f, 22f), status);
        }

        private void UndoLast()
        {
            if (placed.Count == 0)
                return;

            int index = placed.Count - 1;
            placed[index].Remove();
            placed.RemoveAt(index);
        }

        private void ResetBoard()
        {
            while (placed.Count > 0)
                UndoLast();
            controller.Begin(Small, small);
        }

        private void OnDestroy()
        {
            Destroy(floorMaterial);
            Destroy(blockedMaterial);
            Destroy(previewMaterial);
            Destroy(pieceMaterial);
        }
    }
}
