using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class ShadowMission : MonoBehaviour
{
    public IndoorPlayerController player;
    public EnemyPatrolChase enemy;
    public Transform[] terminals;
    public Transform extraction;

    private int recovered;
    private bool started, failed, complete, paused;
    private float timeBeforePause = 1f;
    private static readonly string[] Objectives = { "Experimental Laboratory", "Security Control Room", "Equipment Storage" };
    private static readonly Color Cyan = new Color(.27f, .93f, .88f);
    private static readonly Color Amber = new Color(1f, .72f, .39f);
    private static readonly Color Ink = new Color(.026f, .052f, .078f, .96f);
    private GUIStyle label, button;

    private void Start()
    {
        player.enabled = false;
        enemy.enabled = false;
    }

    private void Begin()
    {
        started = true;
        player.enabled = true;
        enemy.enabled = true;
    }

    private void Update()
    {
        if (!started)
        {
            if (Input.GetKeyDown(KeyCode.Return)) Begin();
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape) && !failed && !complete) SetPaused(!paused);
        if (Input.GetKeyDown(KeyCode.R))
        {
            Restart();
            return;
        }
        if (paused || failed || complete) return;

        if (Input.GetKeyDown(KeyCode.E) && NearTarget())
        {
            if (recovered == terminals.Length) complete = true;
            else terminals[recovered++].gameObject.SetActive(false);
        }

        failed = !complete && enemy.CanCapture;
        if (failed || complete)
        {
            enemy.enabled = false;
            player.enabled = false;
        }
    }

    private void SetPaused(bool value)
    {
        if (paused == value) return;
        paused = value;
        if (value) timeBeforePause = Time.timeScale;
        Time.timeScale = value ? 0f : timeBeforePause;
        if (player.view != null) player.view.enabled = !value;
    }

    private void Restart()
    {
        SetPaused(false);
        SceneManager.LoadScene(gameObject.scene.name);
    }

    private void OnDestroy()
    {
        if (paused) Time.timeScale = timeBeforePause;
    }

    private bool NearTarget() => Vector3.Distance(player.transform.position,
        (recovered < terminals.Length ? terminals[recovered] : extraction).position) < 2.1f;

    private void OnGUI()
    {
        label ??= new GUIStyle(GUI.skin.label) { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"),
            padding = new RectOffset(0, 0, 0, 0), alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
        button ??= new GUIStyle(GUI.skin.button) { font = label.font, fontStyle = FontStyle.Bold };
        float unit = Mathf.Clamp(Screen.height / 720f, .72f, 1.8f);
        int margin = Mathf.RoundToInt(24 * unit);

        if (!started)
        {
            DrawMenu(unit, margin);
            return;
        }

        if (paused)
        {
            DrawPause(unit, margin);
            return;
        }

        float cardWidth = Mathf.Min(430 * unit, Screen.width - 2 * margin);
        Panel(new Rect(margin, margin, cardWidth, 104 * unit), Ink);
        Panel(new Rect(margin, margin, 3 * unit, 104 * unit), Cyan);
        float lineX = margin + 15 * unit;
        float textWidth = cardWidth - 26 * unit;
        Text(new Rect(lineX, margin + 7 * unit, textWidth, 24 * unit), "MISSION OBJECTIVE", 13 * unit, Cyan, true);
        string objective = recovered < Objectives.Length ? Objectives[recovered] : "Return to Reception";
        Text(new Rect(lineX, margin + 32 * unit, textWidth, 32 * unit), objective, 22 * unit, Color.white, true);
        Text(new Rect(lineX, margin + 67 * unit, textWidth, 26 * unit),
            $"INTEL {recovered}/{Objectives.Length}", 14 * unit, new Color(.74f, .83f, .89f), false);

        bool alert = enemy.State == EnemyPatrolChase.BehaviourState.Chase ||
            enemy.State == EnemyPatrolChase.BehaviourState.Detection;
        float statusWidth = 151 * unit;
        float statusY = Screen.width >= cardWidth + statusWidth + margin * 3 ? margin : margin + 114 * unit;
        float statusX = Screen.width - margin - statusWidth;
        Panel(new Rect(statusX, statusY, statusWidth, 55 * unit), Ink);
        Text(new Rect(statusX + 12 * unit, statusY + 4 * unit, statusWidth, 20 * unit),
            "SENTINEL", 12 * unit, Color.white, false);
        string status = enemy.State switch
        {
            EnemyPatrolChase.BehaviourState.Chase => "CHASE",
            EnemyPatrolChase.BehaviourState.Detection => "DETECTED",
            EnemyPatrolChase.BehaviourState.ReturnToPatrol => "RETURNING",
            _ => "PATROL"
        };
        Text(new Rect(statusX + 12 * unit, statusY + 23 * unit, statusWidth, 25 * unit),
            status, 17 * unit, alert ? Amber : Cyan, true);

        if (!complete && !failed && NearTarget())
        {
            float width = Mathf.Min(300 * unit, Screen.width - 2 * margin);
            float x = (Screen.width - width) * .5f;
            float y = Screen.height - margin - 51 * unit;
            Panel(new Rect(x, y, width, 42 * unit), Ink);
            Text(new Rect(x + 12 * unit, y, width - 24 * unit, 42 * unit),
                recovered == terminals.Length ? "[E] Extract" : "[E] Download intel", 18 * unit, Cyan, true);
        }

        if (!complete && !failed) return;
        Panel(new Rect(0, 0, Screen.width, Screen.height), new Color(.015f, .025f, .04f, .84f));
        float resultWidth = Mathf.Min(455 * unit, Screen.width - 2 * margin);
        float resultX = (Screen.width - resultWidth) * .5f;
        float resultY = Screen.height * .40f;
        Panel(new Rect(resultX, resultY, resultWidth, 134 * unit), Ink);
        Panel(new Rect(resultX, resultY, resultWidth, 3 * unit), complete ? Cyan : Amber);
        Text(new Rect(resultX + 20 * unit, resultY + 15 * unit, resultWidth - 35 * unit, 40 * unit),
            complete ? "EXTRACTION COMPLETE" : "OPERATIVE DETAINED", 25 * unit, Color.white, true);
        button.fontSize = Mathf.RoundToInt(15 * unit);
        if (GUI.Button(new Rect(resultX + 20 * unit, resultY + 72 * unit, 156 * unit, 38 * unit),
                "Restart [R]", button)) Restart();
    }

    private void DrawPause(float unit, int margin)
    {
        float width = Mathf.Min(364 * unit, Screen.width - 2 * margin);
        float x = (Screen.width - width) * .5f;
        float y = (Screen.height - 234 * unit) * .5f;
        Panel(new Rect(0, 0, Screen.width, Screen.height), new Color(.015f, .025f, .04f, .63f));
        Panel(new Rect(x, y, width, 234 * unit), Ink);
        Panel(new Rect(x, y, width, 3 * unit), Cyan);
        Rect Row(float offset, float height) => new Rect(x + 16 * unit, y + offset * unit, width - 32 * unit, height * unit);
        Text(Row(12, 35), "MISSION PAUSED", 23 * unit, Color.white, true);
        button.fontSize = Mathf.RoundToInt(15 * unit);
        if (GUI.Button(Row(60, 35), "Resume [Esc]", button)) SetPaused(false);
        if (GUI.Button(Row(104, 35), "Restart [R]", button)) Restart();
        int quality = QualitySettings.GetQualityLevel();
        if (GUI.Button(Row(149, 35), "Graphics: " + QualitySettings.names[quality], button))
        {
            QualitySettings.SetQualityLevel(quality == 0 ? 1 : 0, true);
            if (player.view != null) ShadowFacility.ApplyCameraQuality(player.view.GetComponent<Camera>());
        }
        Text(Row(192, 25), "WASD  Move     Shift  Run     E  Interact", 13 * unit, Cyan, false);
    }

    private void DrawMenu(float unit, int margin)
    {
        float width = Mathf.Min(488 * unit, Screen.width - 2 * margin);
        float x = margin * 1.5f;
        if (x + width > Screen.width - margin) x = margin;
        float y = (Screen.height - 336 * unit) * .52f;
        Panel(new Rect(0, 0, Screen.width, Screen.height), new Color(.013f, .027f, .044f, .34f));
        Panel(new Rect(x, y, width, 336 * unit), Ink);
        Panel(new Rect(x, y, width, 3 * unit), Cyan);
        float inset = 22 * unit;
        Rect Row(float offset, float height) => new Rect(x + inset, y + offset * unit, width - inset * 2, height * unit);
        Text(Row(17, 25), "RESEARCH FACILITY INFILTRATION", 13 * unit, Cyan, true);
        Text(Row(49, 49), "OPERATION SHADOW", Mathf.Min(36 * unit, width / 12f), Color.white, true);
        Text(Row(111, 29), "Recover three intel caches and extract at Reception.", 16 * unit, Color.white, false);
        button.fontSize = Mathf.RoundToInt(17 * unit);
        if (GUI.Button(Row(158, 44), "Begin operation [Enter]", button)) Begin();
        Text(Row(219, 24), "WASD / Arrows   Move     Shift   Run", 15 * unit, Color.white, false);
        Text(Row(246, 24), "Right mouse drag   Camera     E   Interact     Esc   Pause", 14 * unit, Color.white, false);
        Text(Row(289, 24), "CSC495  /  LAB 09  /  FA23-BSE-144", 13 * unit, Cyan, true);
        if (player.animator != null && player.animator.isHuman)
            Text(Row(313, 17), "Unity-chan assets  \u00A9 Unity Technologies Japan / UCL", 11 * unit, Color.white, false);
    }

    private void Text(Rect rect, string value, float size, Color color, bool bold)
    {
        rect.x = Mathf.Round(rect.x);
        rect.y = Mathf.Round(rect.y);
        if (rect.width <= 0f || rect.height <= 0f) return;
        label.fontSize = Mathf.RoundToInt(size);
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        var content = new GUIContent(value);
        float textWidth = label.CalcSize(content).x;
        if (textWidth > rect.width)
            label.fontSize = Mathf.Max(10, Mathf.FloorToInt(label.fontSize * rect.width / textWidth));
        label.normal.textColor = color;
        GUI.Label(rect, content, label);
    }

    private static void Panel(Rect bounds, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(bounds, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}