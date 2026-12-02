using UnityEngine;

public class JumpLevelBuilder : MonoBehaviour
{
    [SerializeField] private float gapHeight = 12f;
    [SerializeField] private float halfWidth = 13.5f;

    [SerializeField] private Color solidColor = new Color(0.25f, 0.28f, 0.35f);
    [SerializeField] private Color platformColor = new Color(0.45f, 0.55f, 0.7f);
    [SerializeField] private Color tapLineColor = new Color(1f, 0.85f, 0.2f, 0.6f);
    [SerializeField] private Color holdLineColor = new Color(0.3f, 1f, 0.4f, 0.6f);

    private Sprite square;

    private void Awake()
    {
        square = MakeSquareSprite();
        BuildBounds();
        BuildPlatforms();
        BuildMarkers();
        SetupCamera();
        SpawnPlayer();
    }

    private void BuildBounds()
    {
        float wallCentre = halfWidth + 0.5f;
        float mid = gapHeight * 0.5f;

        Block("Floor", new Vector2(0f, -0.5f), new Vector2(halfWidth * 2f + 2f, 1f), solidColor);
        Block("Ceiling", new Vector2(0f, gapHeight + 0.5f), new Vector2(halfWidth * 2f + 2f, 1f), solidColor);
        Block("Wall Left", new Vector2(-wallCentre, mid), new Vector2(1f, gapHeight + 2f), solidColor);
        Block("Wall Right", new Vector2(wallCentre, mid), new Vector2(1f, gapHeight + 2f), solidColor);
    }

    private void BuildPlatforms()
    {
        const float thick = 0.4f;
        const float width = 4f;


        Platform("Tap Platform 2.8m", -8f, 2.8f, width, thick, false);
        Platform("Hold Platform 4.8m", 3f, 4.8f, width, thick, false);
        Platform("Double Jump Platform 7.5m", 8f, 7.5f, width, thick, false);

        Platform("Tap Platform (Ceiling)", 8f, gapHeight - 2.8f, width, thick, true);
        Platform("Hold Platform (Ceiling)", -3f, gapHeight - 4.8f, width, thick, true);
        Platform("Double Jump Platform (Ceiling)", -8f, gapHeight - 7.5f, width, thick, true);
    }

    private void BuildMarkers()
    {
        float length = halfWidth * 2f;


        Marker("Marker 3m", 3f, length, tapLineColor);
        Marker("Marker 5m", 5f, length, holdLineColor);

        Marker("Marker 3m (Ceiling)", gapHeight - 3f, length, tapLineColor);
        Marker("Marker 5m (Ceiling)", gapHeight - 5f, length, holdLineColor);
    }

    private void SetupCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cam = camObject.AddComponent<Camera>();
            camObject.AddComponent<AudioListener>();
        }

        cam.orthographic = true;
        cam.orthographicSize = gapHeight * 0.5f + 2f;
        cam.transform.position = new Vector3(0f, gapHeight * 0.5f, -10f);
        cam.backgroundColor = new Color(0.07f, 0.08f, 0.1f);
        cam.clearFlags = CameraClearFlags.SolidColor;
    }

    private void SpawnPlayer()
    {
        GameObject player = new GameObject("Player");
        player.transform.position = new Vector3(0f, 0.5f, 0f);

        SpriteRenderer sr = player.AddComponent<SpriteRenderer>();
        sr.sprite = square;
        sr.color = Color.cyan;
        sr.sortingOrder = 5;

        player.AddComponent<PlayerJumpController>();
    }


    private GameObject Block(string name, Vector2 centre, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform);
        go.transform.position = centre;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = square;
        sr.color = color;

        go.AddComponent<BoxCollider2D>();
        return go;
    }

    private void Platform(string name, float x, float surfaceY, float width, float thick, bool hanging)
    {
        float centreY = hanging ? surfaceY + thick * 0.5f : surfaceY - thick * 0.5f;
        Block(name, new Vector2(x, centreY), new Vector2(width, thick), platformColor);
    }

    private void Marker(string name, float y, float length, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform);
        go.transform.position = new Vector3(0f, y, 0f);
        go.transform.localScale = new Vector3(length, 0.05f, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = square;
        sr.color = color;
        sr.sortingOrder = -1;
    }

    private static Sprite MakeSquareSprite()
    {
        Texture2D tex = new Texture2D(4, 4) { filterMode = FilterMode.Point };
        Color[] pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
    }

    private void OnGUI()
    {
        GUI.Label(new Rect(Screen.width - 330, 10, 320, 20), "Yellow line = 3m tap height (floor and ceiling)");
        GUI.Label(new Rect(Screen.width - 330, 30, 320, 20), "Green line = 5m hold height (floor and ceiling)");
    }
}
