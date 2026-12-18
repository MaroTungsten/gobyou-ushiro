using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed partial class EchoStage : MonoBehaviour
{
    private const float LayoutWidth = 1200;
    private const float LayoutHeight = 740;
    private const float PlayHeight = 568;
    private const float WorldScale = 54;
    private const float WorldWidth = LayoutWidth / WorldScale;

    private static readonly Color Ink = new Color32(28, 22, 33, 255);
    private static readonly Color Line = new Color32(106, 76, 83, 255);
    private static readonly Color Mist = new Color32(199, 168, 157, 255);
    private static readonly Color White = new Color32(255, 236, 211, 255);
    private static readonly Color Cyan = new Color32(158, 239, 226, 255);
    private static readonly Color Orange = new Color32(255, 189, 117, 255);
    private static readonly Color Violet = new Color32(214, 178, 246, 255);

    private readonly EchoStageSimulation stage = new EchoStageSimulation();
    private EchoStageLayout Layout => stage.Layout;
    private bool LastChapter => stage.Chapter == EchoStageLayout.Chapters.Length - 1;
    private AudioClip footstep;
    private AudioClip homeChime;
    private bool heardHomeChime;
    private AudioSource steps;
    private AudioSource echoSteps;
    private Font font;
    private GUIStyle label;
    private Vector2 previousPlayer;
    private Vector2 previousEcho;
    private Vector2 renderPlayer;
    private Vector2 renderEcho;
    private Vector2 view;
    private bool jumpQueued;
    private float plateHold;
    private float woodPlateLastContact;
    private bool woodPlateRecorded;
    private float relayHold;
    private float relayLastContact;
    private bool relayRecorded;
    private bool heardFirstFootstep;
    private float firstFootstepHintUntil;
    private float retryMessageUntil;
    private float gravityHintUntil;

    private void Awake()
    {
        Camera stageCamera = GetComponent<Camera>();
        stageCamera.clearFlags = CameraClearFlags.SolidColor;
        stageCamera.cullingMask = 0;
        stageCamera.backgroundColor = Ink;
        font = Font.CreateDynamicFontFromOSFont(new[] { "Yu Gothic UI", "Meiryo", "Noto Sans CJK JP", "Hiragino Sans" }, 24);
        CreateSceneryTextures();
        CreateFootsteps();
        homeChime = CreateHomeChime();
        if (EchoOpeningFilm.ConsumeStageEntry()) SnapView();
        else BeginOpening();
    }

    private void OnDestroy()
    {
        DestroySceneryTextures();
        if (footstep != null) Destroy(footstep);
        if (homeChime != null) Destroy(homeChime);
        if (font != null) Destroy(font);
    }

    private void Update()
    {
        if (opening)
        {
            UpdateOpening();
            return;
        }
        if (stage.Cleared && Input.GetKeyDown(KeyCode.Return))
        {
            bool startOver = LastChapter;
            stage.LoadChapter(startOver ? 0 : stage.Chapter + 1);
            ResetControls(false);
            if (startOver) BeginOpening();
            return;
        }
        if (Input.GetKeyDown(KeyCode.R))
        {
            stage.Reset();
            ResetControls(false);
            return;
        }
        if (Input.GetKeyDown(KeyCode.T) && !stage.Cleared)
        {
            stage.Respawn();
            ResetControls(true);
            return;
        }
        if (stage.Cleared) return;

        Vector2 gravityKey = Vector2.zero;
        if (Input.GetKeyDown(KeyCode.G)) gravityKey = Vector2.up;
        else if (Input.GetKeyDown(KeyCode.Q)) gravityKey = Vector2.left;
        else if (Input.GetKeyDown(KeyCode.E)) gravityKey = Vector2.right;
        if (gravityKey != Vector2.zero)
            gravityHintUntil = stage.ToggleGravity(gravityKey) ? 0f : Time.time + 1.4f;
        jumpQueued |= Input.GetKeyDown(KeyCode.Space);
    }

    private void FixedUpdate()
    {
        if (opening) return;
        previousPlayer = stage.Player;
        previousEcho = stage.Echo.Position;
        if (stage.Cleared) return;

        bool moveRight = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);
        bool moveLeft = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A);
        float horizontalInput = (moveRight ? 1 : 0) - (moveLeft ? 1 : 0);
        bool repeatJump = stage.InClimbLane && Input.GetKey(KeyCode.Space);
        if (stage.Tick(horizontalInput, jumpQueued || repeatJump))
        {
            ResetControls(true);
            return;
        }

        if (LastChapter && !heardHomeChime && stage.Player.x >= Layout.Exit.xMin - 2.35f)
        {
            heardHomeChime = true;
            steps.PlayOneShot(homeChime, .32f);
        }
        if (stage.PlayerFootstep) steps.PlayOneShot(footstep, .34f);
        if (stage.EchoVisible && stage.Echo.Footstep)
        {
            echoSteps.panStereo = Mathf.Clamp((stage.Echo.Position.x - stage.Player.x) * .05f, -.36f, .36f);
            echoSteps.PlayOneShot(footstep, .25f);
            if (stage.Chapter == 0 && !stage.WoodGatePassed && !heardFirstFootstep)
            {
                heardFirstFootstep = true;
                firstFootstepHintUntil = Time.time + 1.8f;
            }
        }
        jumpQueued = false;
        plateHold = stage.PlayerOnWoodPlate ? plateHold + Time.fixedDeltaTime : 0f;
        if (stage.PlayerOnWoodPlate) woodPlateLastContact = Time.fixedTime;
        woodPlateRecorded |= plateHold >= 1f;
        relayHold = stage.PlayerOnEchoSwitch ? relayHold + Time.fixedDeltaTime : 0f;
        if (stage.PlayerOnEchoSwitch) relayLastContact = Time.fixedTime;
        relayRecorded |= relayHold >= 2f;
    }

    private void LateUpdate()
    {
        if (opening)
        {
            UpdateOpeningCamera();
            return;
        }
        bool echoStays = stage.EchoVisible && !(LastChapter && stage.Cleared);
        echoOpacity = Mathf.MoveTowards(echoOpacity, echoStays ? 1f : 0f, Time.deltaTime * 2.8f);
        float alpha = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
        renderPlayer = Vector2.Lerp(previousPlayer, stage.Player, alpha);
        renderEcho = Vector2.Lerp(previousEcho, stage.Echo.Position, alpha);
        view = Vector2.Lerp(view, CameraTarget(renderPlayer), 1f - Mathf.Exp(-10f * Time.deltaTime));
    }

    private void ResetControls(bool retry)
    {
        jumpQueued = woodPlateRecorded = relayRecorded = heardFirstFootstep = heardHomeChime = false;
        plateHold = relayHold = gravityHintUntil = firstFootstepHintUntil = 0f;
        woodPlateLastContact = relayLastContact = Time.fixedTime;
        retryMessageUntil = retry ? Time.time + 1.3f : 0f;
        SnapView();
    }

    private void SnapView()
    {
        echoOpacity = 0f;
        previousPlayer = renderPlayer = stage.Player;
        previousEcho = renderEcho = stage.Echo.Position;
        view = CameraTarget(renderPlayer);
    }

    private Vector2 CameraTarget(Vector2 player)
    {
        return new Vector2(
            Mathf.Clamp(player.x - 10.5f, -1.25f, Layout.WorldEnd - WorldWidth),
            Mathf.Max(player.y + .85f, 2.35f));
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (label == null)
            label = new GUIStyle(GUI.skin.label) { font = font != null ? font : GUI.skin.font, padding = new RectOffset() };

        float scale = Mathf.Min(Screen.width / LayoutWidth, Screen.height / LayoutHeight);
        if (scale <= 0) return;
        Vector2 origin = new Vector2((Screen.width - LayoutWidth * scale) * .5f,
            (Screen.height - LayoutHeight * scale) * .5f);
        Matrix4x4 previousMatrix = GUI.matrix;
        Color previousColor = GUI.color;
        Fill(new Rect(0, 0, Screen.width, Screen.height), Ink);
        GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale, scale, 1));

        GUI.BeginGroup(new Rect(0, 81, LayoutWidth, PlayHeight));
        DrawWorld();
        GUI.EndGroup();
        if (opening)
            DrawOpening();
        else
        {
            DrawInterface();
            if (stage.Cleared) DrawClear();
        }

        GUI.matrix = previousMatrix;
        GUI.color = previousColor;
    }

    private void DrawInterface()
    {
        Fill(new Rect(0, 80, LayoutWidth, 1), Line);
        Fill(new Rect(0, 649, LayoutWidth, 1), Line);
        Write(new Rect(33, 12, 325, 40), "五秒うしろ", 31, White, bold: true);
        Write(new Rect(36, 52, 340, 18), $"{stage.Chapter + 1} / {EchoStageLayout.Chapters.Length}   {Layout.Title}", 14, Mist);

        Color gravityColor = stage.InsideGravityField ? Violet : Mist;
        var gravityBadge = new Rect(983, 20, 183, 40);
        Outline(gravityBadge, stage.InsideGravityField ? Violet : Line, 1);
        Write(gravityBadge, stage.InsideGravityField ? "重力 " + GravityArrow() : "重力固定 ↓",
            17, gravityColor, TextAnchor.MiddleCenter, true);

        Write(new Rect(35, 657, 1130, 34), Hint(), 20, White, bold: true);
        Write(new Rect(36, 699, 1128, 22),
            stage.InsideGravityField
                ? "← / →　移動      Space　ジャンプ      G↑ Q← E→　重力（同じキーで下向き）      T　再開"
                : "← / → または A / D　移動      Space　ジャンプ      T　再開      R　最初から",
            15, Mist);
    }

    private string Hint()
    {
        if (Time.time < gravityHintUntil) return "重力を切り替えられるのは、しめ縄の内側だけ。";
        if (Time.time < retryMessageUntil) return "石灯籠の近くから再開。";
        if (Layout.HasShuttle) return ShuttleHint();
        if (stage.Chapter != 0)
        {
            if (Layout.ClimbLane.width > 0 && stage.Checkpoint < 2) return ClimbHint();
            return LanternHint();
        }

        if (!stage.WoodGatePassed)
        {
            if (stage.EchoOnWoodPlate) return "木戸が開いた。";
            if (Time.time < firstFootstepHintUntil) return "……後ろに、誰かいる？";
            if (stage.PlayerOnWoodPlate && !woodPlateRecorded) return "踏み石に乗ると、木戸が開く。";
            if (woodPlateRecorded)
                return ReplayEnded(woodPlateLastContact) ? "踏み石に戻って、もう一度少し待とう。" : "木戸の手前で、もう少し待ってみよう。";
            if (stage.EchoVisible && stage.Player.x > 3.35f) return "……後ろに、誰かいる？";
            return "";
        }
        if (stage.Checkpoint == 3) return LanternHint();
        if (stage.Checkpoint == 2) return "石段の先に、しめ縄が見える。";
        return ClimbHint();
    }

    private string ClimbHint()
    {
        if (stage.Player.y > Layout.ClimbLane.yMax + 3.6f)
            return "降りるときは、人影から少し横にずれよう。";
        if (stage.InClimbLane && stage.Player.y >= Layout.ClimbLane.yMax)
            return "上の石段に届く高さだ。次のジャンプで右へ。";
        if (stage.InClimbLane)
            return "人影の上からまたジャンプ。Space を押し続けても跳べる。";
        return stage.Chapter == 0 ? "色の薄れた札に、かすかに矢印が残っている。" : "石段の上に青い灯籠が見える。";
    }

    private string ShuttleHint()
    {
        if (stage.ShuttleArrived) return "対岸に着いた。木戸を抜けよう。";
        if (stage.ShuttleMoving) return "対岸まで、渡し台に乗っていよう。";
        if (stage.RidingShuttle && stage.EchoOnSwitch) return "人影が灯籠に着いた。";
        if (relayRecorded && ReplayEnded(relayLastContact))
            return "灯籠に戻って少し待つか、T で石灯籠からやり直そう。";
        if (stage.RidingShuttle) return "渡し台の上で、人影が灯籠へ着くのを待とう。";
        if (stage.PlayerOnEchoSwitch && !relayRecorded)
            return $"灯籠のそばで待つ　{relayHold:0.0} / 2.0 秒";
        if (relayRecorded) return "右へ進み、渡し台に乗ろう。";
        return "沢の手前にある青い灯籠で、少し立ち止まろう。";
    }

    private string LanternHint()
    {
        if (stage.ExitGateOpen)
        {
            if (!LastChapter) return "ふたつの灯籠が灯った。木戸を抜けよう。";
            return heardHomeChime ? "赤い風鈴。うちの玄関だ。" : "鳥居の向こうに、家の灯りが見える。";
        }
        if (stage.PlayerOnEchoSwitch && !relayRecorded)
            return $"青い灯籠のそばで待つ　{relayHold:0.0} / 2.0 秒";
        if (relayRecorded && ReplayEnded(relayLastContact))
            return "青い灯籠でもう一度待つか、T で石灯籠からやり直そう。";
        if (stage.PlayerOnSwitch && relayRecorded) return "橙の灯籠で待とう。";
        if (relayRecorded)
            return Layout.EchoSwitchOnCeiling
                ? "しめ縄の外へ進み、橙の灯籠へ。中では G でも下向きに戻せる。"
                : "飛び石を渡り、橙の灯籠へ。";
        if (!Layout.EchoSwitchOnCeiling) return "青い灯籠のそばで、少し立ち止まってみよう。";
        if (stage.Chapter > 0 && !stage.InsideGravityField && stage.Player.x < Layout.GravityField.xMin)
            return "足場を渡り、しめ縄の内側へ。";
        return "しめ縄の内側で G。天井を進み、青い灯籠のそばで2秒止まろう。";
    }

    private static bool ReplayEnded(float lastContact)
    {
        return Time.fixedTime - lastContact > (EchoStageSimulation.DelaySteps + 12) * Time.fixedDeltaTime;
    }

    private void DrawClear()
    {
        Fill(new Rect(0, 0, LayoutWidth, LayoutHeight), new Color32(18, 13, 23, 178));
        if (LastChapter)
        {
            DrawHomeEnding();
            return;
        }
        Rect card = new Rect(278, 226, 644, 273);
        Fill(card, Ink);
        Outline(card, Orange, 1);
        Write(new Rect(card.x, 251, card.width, 33), Layout.Title, 18, Orange, TextAnchor.MiddleCenter);
        string line;
        switch (stage.Chapter)
        {
            case 0: line = "木戸の先にも、足音がした。"; break;
            case 1: line = "「あの灯り……見たことがある」"; break;
            case 2: line = "対岸にも、同じ印の灯籠が立っていた。"; break;
            default: line = "「帰り道の先で、赤い風鈴が鳴ってた」"; break;
        }
        Write(new Rect(card.x, 303, card.width, 45), line, 25, White, TextAnchor.MiddleCenter, true);
        Write(new Rect(card.x, 425, card.width, 28), "Enter　先へ進む",
            18, Orange, TextAnchor.MiddleCenter);
    }

    private void DrawHomeEnding()
    {
        var card = new Rect(48, 185, 666, 360);
        Fill(card, Ink);
        Outline(card, Orange, 1);
        Write(new Rect(80, 211, 596, 33), "帰宅", 18, Orange);
        DrawOldPhoto(new Rect(84, 274, 135, 129));
        Write(new Rect(244, 264, 423, 42), "「ただいま」", 29, White, bold: true);
        Write(new Rect(246, 320, 440, 25), "玄関の古い写真に、あの子が写っていた。", 17, Mist);
        Write(new Rect(246, 352, 440, 25), "ずっと前、この家に住んでいた子だ。", 17, Mist);
        Write(new Rect(84, 435, 590, 29), "風鈴の音に、もうひとつの「ただいま」が重なった。", 19, White);
        Write(new Rect(84, 489, 590, 24), "Enter　最初の参道へ", 16, Orange);
    }

    private static AudioClip CreateHomeChime()
    {
        const int rate = 22050;
        var samples = new float[rate];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)rate;
            float ring = .45f * Mathf.Sin(1480f * t * 2f * Mathf.PI)
                + .34f * Mathf.Exp(-2.9f * t) * Mathf.Sin(2270f * t * 2f * Mathf.PI)
                + .14f * Mathf.Exp(-6f * t) * Mathf.Sin(3180f * t * 2f * Mathf.PI);
            samples[i] = Mathf.Clamp01(t * 450f) * Mathf.Exp(-5.1f * t) * ring;
        }

        AudioClip clip = AudioClip.Create("Red wind chime", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void CreateFootsteps()
    {
        const int rate = 16000;
        var samples = new float[1760];
        uint noise = 0x82a4c5d1;
        float gravel = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            noise = unchecked(noise * 1664525u + 1013904223u);
            float grain = ((noise >> 16) / 32768f) - 1f;
            gravel += .31f * (grain - gravel);
            float t = i / (float)rate;
            float envelope = Mathf.Min(t * 400f, 1f) * Mathf.Exp(-32f * t);
            samples[i] = (gravel * .58f + Mathf.Sin(120f * t * 2f * Mathf.PI) * .12f) * envelope;
        }
        footstep = AudioClip.Create("Stone step", samples.Length, 1, rate, false);
        footstep.SetData(samples, 0);
        steps = gameObject.AddComponent<AudioSource>();
        echoSteps = gameObject.AddComponent<AudioSource>();
        echoSteps.pitch = .82f;
    }

    private string GravityArrow()
    {
        if (stage.Gravity == Vector2.up) return "↑";
        if (stage.Gravity == Vector2.left) return "←";
        if (stage.Gravity == Vector2.right) return "→";
        return "↓";
    }

    private Vector2 WorldPoint(Vector2 point)
    {
        return new Vector2((point.x - view.x) * WorldScale, PlayHeight * .5f - (point.y - view.y) * WorldScale);
    }

    private Rect WorldRect(Rect rect)
    {
        Vector2 corner = WorldPoint(new Vector2(rect.xMin, rect.yMax));
        return new Rect(corner.x, corner.y, rect.width * WorldScale, rect.height * WorldScale);
    }

    private static void Fill(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
    }

    private static void Outline(Rect rect, Color color, float width)
    {
        Fill(new Rect(rect.x, rect.y, rect.width, width), color);
        Fill(new Rect(rect.x, rect.yMax - width, rect.width, width), color);
        Fill(new Rect(rect.x, rect.y + width, width, rect.height - 2 * width), color);
        Fill(new Rect(rect.xMax - width, rect.y + width, width, rect.height - 2 * width), color);
    }

    private void Write(Rect rect, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
    {
        GUI.color = Color.white;
        label.fontSize = size;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.alignment = align;
        label.normal.textColor = color;
        GUI.Label(rect, text, label);
    }
}
