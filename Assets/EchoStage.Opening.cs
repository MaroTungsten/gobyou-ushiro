using UnityEngine;

public sealed partial class EchoStage
{
    private const float OpeningDuration = 7f;
    private bool opening;
    private float openingStartedAt;

    private float OpeningElapsed => Time.unscaledTime - openingStartedAt;

    private void BeginOpening()
    {
        opening = true;
        openingStartedAt = Time.unscaledTime;
        SnapView();
        UpdateOpeningCamera();
    }

    private void UpdateOpeningCamera()
    {
        Vector2 target = CameraTarget(renderPlayer);
        float settle = 1f - Mathf.SmoothStep(0f, 1f, OpeningElapsed / OpeningDuration);
        view = target + new Vector2(1.05f, .85f) * settle;
    }

    private void UpdateOpening()
    {
        if (OpeningElapsed < OpeningDuration &&
            !Input.GetKeyDown(KeyCode.Return) && !Input.GetKeyDown(KeyCode.Space)) return;

        opening = false;
        SnapView();
    }

    private void DrawOpening()
    {
        float elapsed = OpeningElapsed;
        float sceneReveal = Mathf.SmoothStep(0f, 1f, elapsed / .9f);
        Fill(new Rect(0, 81, LayoutWidth, PlayHeight), new Color(Ink.r, Ink.g, Ink.b, 1f - sceneReveal));
        Fill(new Rect(0, 80, LayoutWidth, 1), Line);
        Fill(new Rect(0, 649, LayoutWidth, 1), Line);

        float titleOpacity = Mathf.SmoothStep(0f, 1f, (elapsed - .8f) / .85f);
        Write(new Rect(44, 23, LayoutWidth - 88, 42), "五秒うしろ", 34,
            new Color(White.r, White.g, White.b, titleOpacity), TextAnchor.MiddleCenter, true);
        Write(new Rect(44, 660, LayoutWidth - 88, 40), OpeningCaption(elapsed), 22, White, TextAnchor.MiddleCenter);
        Write(new Rect(44, 705, LayoutWidth - 88, 20), "Enter / Space　先へ", 14, Mist, TextAnchor.MiddleRight);
    }

    private static string OpeningCaption(float elapsed)
    {
        if (elapsed < .75f) return "";
        if (elapsed < 3.75f) return "日が暮れる前に、家に帰ろう。";
        return "いつものように、小さな神社の裏参道を抜ける。";
    }
}
