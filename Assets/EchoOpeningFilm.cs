using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Camera), typeof(AudioListener))]
public sealed class EchoOpeningFilm : MonoBehaviour
{
    private const int FramesPerSecond = 12;
    private const int TotalFrames = 120;
    private const int Columns = 6;
    private const int Rows = 10;
    private const float Width = 960f;
    private const float Height = 540f;

    private static readonly Color Ink = new Color32(28, 22, 33, 255);
    private static readonly Color Cream = new Color32(255, 236, 211, 255);
    private static bool enteredFromFilm;

    [SerializeField] private Texture2D firstFrames = null;
    [SerializeField] private Texture2D lastFrames = null;
    [SerializeField] private AudioClip soundtrack = null;

    private Font font;
    private GUIStyle textStyle;
    private AudioSource sound;
    private float startedAt;
    private bool leaving;

    private float Elapsed => Time.unscaledTime - startedAt;

    internal static bool ConsumeStageEntry()
    {
        bool entered = enteredFromFilm;
        enteredFromFilm = false;
        return entered;
    }

    private void Awake()
    {
        Camera filmCamera = GetComponent<Camera>();
        filmCamera.clearFlags = CameraClearFlags.SolidColor;
        filmCamera.backgroundColor = Ink;
        filmCamera.cullingMask = 0;
        font = Font.CreateDynamicFontFromOSFont(new[] { "Yu Gothic UI", "Meiryo", "Noto Sans CJK JP", "Hiragino Sans" }, 24);

        sound = gameObject.AddComponent<AudioSource>();
        sound.playOnAwake = false;
        sound.spatialBlend = 0f;
        sound.clip = soundtrack;
    }

    private void Start()
    {
        startedAt = Time.unscaledTime;
        if (soundtrack != null) sound.Play();
    }

    private void OnDestroy()
    {
        if (font != null) Destroy(font);
    }

    private void Update()
    {
        if (leaving) return;
        if (Elapsed < TotalFrames / (float)FramesPerSecond &&
            !Input.GetKeyDown(KeyCode.Return) && !Input.GetKeyDown(KeyCode.Space)) return;

        leaving = true;
        sound.Stop();
        enteredFromFilm = true;
        SceneManager.LoadScene("SampleScene");
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (textStyle == null)
            textStyle = new GUIStyle(GUI.skin.label) { font = font != null ? font : GUI.skin.font, padding = new RectOffset() };

        Matrix4x4 originalMatrix = GUI.matrix;
        Color originalColor = GUI.color;
        Fill(new Rect(0, 0, Screen.width, Screen.height), Ink);
        float scale = Mathf.Min(Screen.width / Width, Screen.height / Height);
        Vector2 offset = new Vector2((Screen.width - Width * scale) * .5f, (Screen.height - Height * scale) * .5f);
        GUI.matrix = Matrix4x4.TRS(offset, Quaternion.identity, new Vector3(scale, scale, 1f));

        float elapsed = Elapsed;
        int frame = FrameAt(elapsed);
        Texture2D atlas = frame < Columns * Rows ? firstFrames : lastFrames;
        if (atlas != null)
        {
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, Width, Height), atlas, FrameRegion(frame));
        }

        if (elapsed >= 1f && elapsed < 3.6f)
        {
            Fill(new Rect(279, 447, 402, 49), new Color(Ink.r, Ink.g, Ink.b, .81f));
            Write(new Rect(281, 447, 398, 49), "日が暮れる前に、帰ろう。", 23, Cream, false);
        }
        if (elapsed >= 7.8f)
        {
            float alpha = Mathf.SmoothStep(0f, 1f, (elapsed - 7.8f) / .6f);
            alpha *= 1f - Mathf.SmoothStep(0f, 1f, (elapsed - 9.43f) / .51f);
            Fill(new Rect(329, 41, 302, 73), new Color(Ink.r, Ink.g, Ink.b, alpha * .82f));
            Write(new Rect(330, 41, 300, 73), "五秒うしろ", 38,
                new Color(Cream.r, Cream.g, Cream.b, alpha), true);
        }
        Fill(new Rect(731, 493, 193, 29), new Color(Ink.r, Ink.g, Ink.b, .84f));
        Write(new Rect(735, 493, 185, 29), "Enter / Space　スキップ", 15, Cream, false);

        GUI.matrix = originalMatrix;
        GUI.color = originalColor;
    }

    internal static int FrameAt(float elapsed)
    {
        return Mathf.Clamp(Mathf.FloorToInt(elapsed * FramesPerSecond), 0, TotalFrames - 1);
    }

    internal static Rect FrameRegion(int frame)
    {
        int index = frame % (Columns * Rows);
        return new Rect((index % Columns) / (float)Columns, 1f - (index / Columns + 1) / (float)Rows,
            1f / Columns, 1f / Rows);
    }

    private void Write(Rect area, string caption, int size, Color color, bool bold)
    {
        GUI.color = Color.white;
        textStyle.fontSize = size;
        textStyle.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        textStyle.alignment = TextAnchor.MiddleCenter;
        textStyle.normal.textColor = color;
        GUI.Label(area, caption, textStyle);
    }

    private static void Fill(Rect area, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
    }
}
