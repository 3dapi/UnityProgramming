using UnityEngine;
using UnityEngine.UI;

public sealed class ShootingHud : MonoBehaviour
{
    private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    private static readonly Vector2 TopRight = Vector2.one;
    private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    private static readonly Color PanelColor = new Color32(15, 25, 39, 231);
    private static readonly Color BorderColor = new Color32(68, 100, 123, 210);
    private static readonly Color PrimaryText = new Color32(236, 248, 255, 255);
    private static readonly Color SecondaryText = new Color32(163, 190, 207, 255);
    private static readonly Color GunColor = new Color32(110, 226, 255, 255);
    private static readonly Color MissileColor = new Color32(255, 189, 102, 255);
    private static readonly Color InactiveColor = new Color32(49, 65, 80, 255);

    private GameObject canvasObject;
    private Font font;
    private Text scoreText;
    private Text highScoreText;
    private Text livesText;
    private Text bombsText;
    private Text stageText;
    private Text gunText;
    private Text missileText;
    private Text cheatText;
    private RectTransform stageFill;
    private readonly Image[] gunPips = new Image[5];
    private readonly Image[] missilePips = new Image[5];
    private GameObject messagePanel;
    private Text messageTitle;
    private Text messageSubtitle;
    private GameObject alertPanel;
    private Text alertText;
    private float alertUntil;

    private int lastScore = -1;
    private int lastHighScore = -1;
    private int lastLives = -1;
    private int lastGun = -1;
    private int lastMissile = -1;
    private int lastBombs = -1;
    private int lastStage = -1;
    private float lastProgress = -1f;

    public void Build()
    {
        if (canvasObject != null)
            return;

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        canvasObject = new GameObject("Shooting HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600f, 900f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;

        RectTransform root = canvasObject.GetComponent<RectTransform>();
        BuildScorePanel(root);
        BuildWeaponsPanel(root);
        BuildStagePanel(root);
        BuildControls(root);
        BuildMessagePanel(root);
        BuildAlertPanel(root);

        UpdateHud(0, 0, 3, 1, 0, 3, 1, 0f);
    }

    public void UpdateHud(int score, int highScore, int lives, int gun, int missile, int bombs, int stage, float progress)
    {
        if (canvasObject == null)
            Build();

        if (lastScore != score)
        {
            lastScore = score;
            scoreText.text = score.ToString("D7");
        }

        if (lastHighScore != highScore)
        {
            lastHighScore = highScore;
            highScoreText.text = highScore.ToString("D7");
        }

        if (lastLives != lives)
        {
            lastLives = lives;
            livesText.text = "LIFE  " + Mathf.Max(0, lives).ToString("D2");
        }

        if (lastBombs != bombs)
        {
            lastBombs = bombs;
            bombsText.text = "BOMB  " + Mathf.Max(0, bombs).ToString("D2");
        }

        if (lastGun != gun)
        {
            lastGun = gun;
            UpdateWeapon(gunText, gunPips, gun, GunColor);
        }

        if (lastMissile != missile)
        {
            lastMissile = missile;
            UpdateWeapon(missileText, missilePips, missile, MissileColor);
        }

        if (lastStage != stage)
        {
            lastStage = stage;
            stageText.text = "STAGE " + stage.ToString("D2");
        }

        progress = Mathf.Clamp01(progress);
        if (!Mathf.Approximately(lastProgress, progress))
        {
            lastProgress = progress;
            stageFill.anchorMax = new Vector2(progress, 1f);
        }
    }

    public void ShowMessage(string title, string subtitle)
    {
        Build();
        messageTitle.text = title;
        messageSubtitle.text = subtitle;
        messagePanel.SetActive(true);
    }

    public void HideMessage()
    {
        if (messagePanel != null)
            messagePanel.SetActive(false);
    }

    public void ShowAlert(string text)
    {
        Build();
        alertText.text = text;
        alertUntil = Time.unscaledTime + 2.2f;
        alertPanel.SetActive(true);
    }

    public void SetInvincible(bool enabled)
    {
        Build();
        cheatText.text = (enabled ? "CTRL+I  GOD ON" : "CTRL+I  GOD OFF") + "     CTRL+J  MAX";
        cheatText.color = enabled ? MissileColor : SecondaryText;
    }

    private void Update()
    {
        if (alertPanel != null && alertPanel.activeSelf && Time.unscaledTime >= alertUntil)
            alertPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (canvasObject != null)
            Destroy(canvasObject);
    }

    private void BuildScorePanel(RectTransform root)
    {
        RectTransform panel = CreatePanel(root, "Score and Supplies", TopLeft, TopLeft,
            new Vector2(24f, -18f), new Vector2(310f, 96f), GunColor);

        AddText(panel, "Score Label", "SCORE", TopLeft, TopLeft, 16f, -5f, 280f, 20f, 15, SecondaryText, TextAnchor.MiddleLeft, FontStyle.Bold);
        scoreText = AddText(panel, "Score", "", TopLeft, TopLeft, 16f, -23f, 280f, 39f, 34, PrimaryText, TextAnchor.MiddleLeft, FontStyle.Bold);
        AddImage(panel, "Divider", TopLeft, TopLeft, 16f, -65f, 278f, 1f, BorderColor);
        livesText = AddText(panel, "Lives", "", TopLeft, TopLeft, 16f, -68f, 130f, 23f, 17, GunColor, TextAnchor.MiddleLeft, FontStyle.Bold);
        bombsText = AddText(panel, "Bombs", "", TopLeft, TopLeft, 158f, -68f, 136f, 23f, 17, MissileColor, TextAnchor.MiddleLeft, FontStyle.Bold);
    }

    private void BuildWeaponsPanel(RectTransform root)
    {
        RectTransform panel = CreatePanel(root, "Weapon Levels", TopCenter, TopCenter,
            new Vector2(0f, -18f), new Vector2(464f, 96f), BorderColor);

        gunText = BuildWeapon(panel, "GUN", 18f, GunColor, gunPips);
        missileText = BuildWeapon(panel, "HOMING", 246f, MissileColor, missilePips);
        AddImage(panel, "Weapon Divider", TopLeft, TopLeft, 232f, -14f, 1f, 68f, BorderColor);
    }

    private Text BuildWeapon(RectTransform panel, string name, float x, Color color, Image[] pips)
    {
        AddText(panel, name + " Label", name, TopLeft, TopLeft, x, -11f, 150f, 27f, 19, color, TextAnchor.MiddleLeft, FontStyle.Bold);
        Text level = AddText(panel, name + " Level", "", TopLeft, TopLeft, x + 145f, -11f, 58f, 27f, 19, PrimaryText, TextAnchor.MiddleRight, FontStyle.Bold);

        AddText(panel, name + " Progress Label", "POWER", TopLeft, TopLeft, x, -42f, 205f, 16f, 12, SecondaryText, TextAnchor.MiddleLeft, FontStyle.Bold);
        for (int i = 0; i < pips.Length; i++)
        {
            pips[i] = AddImage(panel, name + " Power " + (i + 1), TopLeft, TopLeft,
                x + i * 42f, -64f, 36f, 15f, InactiveColor);
        }

        return level;
    }

    private static void UpdateWeapon(Text label, Image[] pips, int level, Color color)
    {
        label.text = "LV " + Mathf.Clamp(level, 0, 5);
        for (int i = 0; i < pips.Length; i++)
            pips[i].color = i < level ? color : InactiveColor;
    }

    private void BuildStagePanel(RectTransform root)
    {
        RectTransform panel = CreatePanel(root, "Records and Stage", TopRight, TopRight,
            new Vector2(-24f, -18f), new Vector2(310f, 96f), MissileColor);

        AddText(panel, "High Score Label", "HIGH SCORE", TopLeft, TopLeft, 16f, -5f, 278f, 20f, 15, SecondaryText, TextAnchor.MiddleRight, FontStyle.Bold);
        highScoreText = AddText(panel, "High Score", "", TopLeft, TopLeft, 16f, -23f, 278f, 39f, 34, PrimaryText, TextAnchor.MiddleRight, FontStyle.Bold);
        AddImage(panel, "Divider", TopLeft, TopLeft, 16f, -65f, 278f, 1f, BorderColor);
        stageText = AddText(panel, "Stage", "", TopLeft, TopLeft, 16f, -68f, 105f, 23f, 16, SecondaryText, TextAnchor.MiddleLeft, FontStyle.Bold);
        Image track = AddImage(panel, "Stage Progress Track", TopLeft, TopLeft, 122f, -75f, 172f, 11f, InactiveColor);
        stageFill = AddImage(track.rectTransform, "Stage Progress Fill", TopLeft, TopLeft, 0f, 0f, 0f, 0f, MissileColor).rectTransform;
        stageFill.anchorMin = Vector2.zero;
        stageFill.anchorMax = Vector2.up;
        stageFill.offsetMin = Vector2.zero;
        stageFill.offsetMax = Vector2.zero;
    }

    private void BuildMessagePanel(RectTransform root)
    {
        RectTransform panel = CreatePanel(root, "Mission Message", Center, Center,
            Vector2.zero, new Vector2(780f, 248f), GunColor);
        messagePanel = panel.gameObject;
        AddImage(panel, "Accent", TopCenter, TopCenter, 0f, -1f, 210f, 5f, GunColor);
        messageTitle = AddText(panel, "Title", "", TopCenter, TopCenter, 0f, -20f, 730f, 62f, 44, PrimaryText, TextAnchor.MiddleCenter, FontStyle.Bold);
        AddImage(panel, "Rule", TopCenter, TopCenter, 0f, -92f, 420f, 1f, BorderColor);
        messageSubtitle = AddText(panel, "Subtitle", "", TopCenter, TopCenter, 0f, -106f, 720f, 126f, 23, SecondaryText, TextAnchor.MiddleCenter);
        messageSubtitle.resizeTextForBestFit = true;
        messageSubtitle.resizeTextMinSize = 16;
        messageSubtitle.resizeTextMaxSize = 23;
        messageTitle.resizeTextForBestFit = true;
        messageTitle.resizeTextMinSize = 24;
        messageTitle.resizeTextMaxSize = 44;
        messagePanel.SetActive(false);
    }

    private void BuildControls(RectTransform root)
    {
        Vector2 bottom = new Vector2(.5f, 0f);
        AddImage(root, "Controls Backdrop", bottom, bottom, 0f, 2f, 1180f, 28f,
            new Color32(13, 23, 35, 226));
        AddText(root, "Controls", "WASD / ARROWS  MOVE     Z / SPACE  FIRE     X  BOMB     SHIFT  FOCUS     P  PAUSE",
            bottom, bottom, -190f, 2f, 760f, 28f, 16, SecondaryText, TextAnchor.MiddleCenter, FontStyle.Bold);
        AddImage(root, "Cheat Divider", bottom, bottom, 205f, 6f, 1f, 20f, BorderColor);
        cheatText = AddText(root, "Cheat Controls", "CTRL+I  GOD OFF     CTRL+J  MAX",
            bottom, bottom, 390f, 2f, 350f, 28f, 16, SecondaryText, TextAnchor.MiddleCenter, FontStyle.Bold);
    }

    private void BuildAlertPanel(RectTransform root)
    {
        RectTransform panel = CreatePanel(root, "Pickup Alert", TopCenter, TopCenter,
            new Vector2(0f, -126f), new Vector2(350f, 38f), MissileColor);
        alertPanel = panel.gameObject;
        alertText = AddText(panel, "Alert", "", Center, Center, 0f, 0f, 330f, 34f, 18, MissileColor, TextAnchor.MiddleCenter, FontStyle.Bold);
        alertPanel.SetActive(false);
    }

    private RectTransform CreatePanel(RectTransform parent, string name, Vector2 anchor, Vector2 pivot,
        Vector2 position, Vector2 size, Color accent)
    {
        RectTransform panel = AddImage(parent, name, anchor, pivot, position.x, position.y, size.x, size.y, PanelColor).rectTransform;
        AddImage(panel, "Top Border", TopLeft, TopLeft, 0f, 0f, size.x, 1.5f, BorderColor);
        AddImage(panel, "Bottom Border", TopLeft, TopLeft, 0f, -size.y + 2f, size.x, 2f, BorderColor);
        AddImage(panel, "Left Accent", TopLeft, TopLeft, 0f, 0f, 4f, size.y, accent);
        return panel;
    }

    private Text AddText(RectTransform parent, string name, string value, Vector2 anchor, Vector2 pivot,
        float x, float y, float width, float height, int size, Color color, TextAnchor alignment,
        FontStyle style = FontStyle.Normal)
    {
        GameObject child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        SetRect(child.GetComponent<RectTransform>(), parent, anchor, pivot, x, y, width, height);
        Text label = child.GetComponent<Text>();
        label.font = font;
        label.fontStyle = style;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.text = value;
        label.raycastTarget = false;
        return label;
    }

    private static Image AddImage(RectTransform parent, string name, Vector2 anchor, Vector2 pivot,
        float x, float y, float width, float height, Color color)
    {
        GameObject child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        SetRect(child.GetComponent<RectTransform>(), parent, anchor, pivot, x, y, width, height);
        Image image = child.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void SetRect(RectTransform rect, RectTransform parent, Vector2 anchor, Vector2 pivot,
        float x, float y, float width, float height)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }
}
