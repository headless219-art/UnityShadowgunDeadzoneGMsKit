using UnityEngine;

/// <summary>
/// Standalone offline-only menu shell. It deliberately does not initialize CloudUser,
/// GameCloudManager, LobbyClient, uLink, or the original online frontend.
/// </summary>
public class OfflineMainMenu : MonoBehaviour
{
    private bool showSettings;
    private bool showNextStageNotice;

    private GUIStyle titleStyle;
    private GUIStyle subtitleStyle;
    private GUIStyle buttonStyle;
    private GUIStyle noticeStyle;

    void OnGUI()
    {
        EnsureStyles();

        float screenWidth = Screen.width;
        float screenHeight = Screen.height;
        float panelWidth = Mathf.Min(560.0f, screenWidth * 0.88f);
        float buttonWidth = panelWidth * 0.82f;
        float buttonHeight = Mathf.Max(48.0f, screenHeight * 0.075f);
        float gap = Mathf.Max(12.0f, screenHeight * 0.018f);
        float centerX = (screenWidth - panelWidth) * 0.5f;
        float top = screenHeight * 0.16f;

        GUI.color = new Color(0.035f, 0.055f, 0.085f, 0.96f);
        GUI.Box(new Rect(centerX, top, panelWidth, screenHeight * 0.68f), GUIContent.none);
        GUI.color = Color.white;

        GUI.Label(new Rect(centerX, top + 24.0f, panelWidth, 58.0f), "SHADOWGUN", titleStyle);
        GUI.Label(new Rect(centerX, top + 78.0f, panelWidth, 30.0f), "DEADZONE  |  OFFLINE EDITION", subtitleStyle);

        float buttonX = centerX + (panelWidth - buttonWidth) * 0.5f;
        float buttonY = top + screenHeight * 0.20f;

        if (GUI.Button(new Rect(buttonX, buttonY, buttonWidth, buttonHeight), "OFFLINE DEATHMATCH", buttonStyle))
        {
            showSettings = false;
            showNextStageNotice = true;
        }

        buttonY += buttonHeight + gap;
        if (GUI.Button(new Rect(buttonX, buttonY, buttonWidth, buttonHeight), "SETTINGS", buttonStyle))
        {
            showSettings = !showSettings;
            showNextStageNotice = false;
        }

        buttonY += buttonHeight + gap;
        if (GUI.Button(new Rect(buttonX, buttonY, buttonWidth, buttonHeight), "EXIT", buttonStyle))
        {
            Application.Quit();
        }

        if (showSettings)
        {
            GUI.Label(new Rect(centerX + 12.0f, buttonY + buttonHeight + gap, panelWidth - 24.0f, 48.0f),
                "Settings will be added in a later stage.", noticeStyle);
        }
        else if (showNextStageNotice)
        {
            GUI.Label(new Rect(centerX + 12.0f, buttonY + buttonHeight + gap, panelWidth - 24.0f, 64.0f),
                "Offline menu is active. Deathmatch setup is the next development stage.", noticeStyle);
        }

        GUI.Label(new Rect(centerX, top + screenHeight * 0.60f, panelWidth, 28.0f),
            "NO LOGIN  |  NO SERVER  |  LOCAL MENU", subtitleStyle);
    }

    private void EnsureStyles()
    {
        if (titleStyle != null)
            return;

        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = Mathf.Clamp(Screen.width / 18, 24, 46);
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = Color.white;

        subtitleStyle = new GUIStyle(GUI.skin.label);
        subtitleStyle.fontSize = Mathf.Clamp(Screen.width / 58, 11, 18);
        subtitleStyle.alignment = TextAnchor.MiddleCenter;
        subtitleStyle.normal.textColor = new Color(0.55f, 0.72f, 0.88f, 1.0f);

        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = Mathf.Clamp(Screen.width / 42, 14, 24);
        buttonStyle.fontStyle = FontStyle.Bold;

        noticeStyle = new GUIStyle(GUI.skin.label);
        noticeStyle.fontSize = Mathf.Clamp(Screen.width / 60, 11, 17);
        noticeStyle.alignment = TextAnchor.MiddleCenter;
        noticeStyle.wordWrap = true;
        noticeStyle.normal.textColor = new Color(0.90f, 0.93f, 0.97f, 1.0f);
    }
}
