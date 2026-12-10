using UnityEngine;

public class MenuNavigation : MonoBehaviour
{
    [Header("Authentication Panels")]
    public GameObject signInPanel;
    public GameObject signUpPanel;
    public GameObject forgotPasswordPanel;
    public GameObject createUsernamePanel;

    [Header("Main Menu Panels")]
    public GameObject mainMenuPanel;
    public GameObject playerProfilePanel;
    public GameObject scoreHistoryPanel;
    public GameObject settingsPanel;

    void Start()
    {
        if (signInPanel != null)
        {
            ShowSignIn();
        }
        else if (mainMenuPanel != null)
        {
            ShowMainMenu();
        }
    }

    void HideAllPanels()
    {
        if (signInPanel != null)
            signInPanel.SetActive(false);

        if (signUpPanel != null)
            signUpPanel.SetActive(false);

        if (forgotPasswordPanel != null)
            forgotPasswordPanel.SetActive(false);

        if (createUsernamePanel != null)
            createUsernamePanel.SetActive(false);

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        if (playerProfilePanel != null)
            playerProfilePanel.SetActive(false);

        if (scoreHistoryPanel != null)
            scoreHistoryPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    void ShowPanel(GameObject panel)
    {
        if (panel == null)
            return;

        HideAllPanels();
        panel.SetActive(true);
    }

    public void ShowSignIn()
    {
        ShowPanel(signInPanel);
    }

    public void ShowSignUp()
    {
        ShowPanel(signUpPanel);
    }

    public void ShowForgotPassword()
    {
        ShowPanel(forgotPasswordPanel);
    }

    public void ShowCreateUsername()
    {
        ShowPanel(createUsernamePanel);
    }

    public void ShowMainMenu()
    {
        ShowPanel(mainMenuPanel);
    }

    public void ShowPlayerProfile()
    {
        ShowPanel(playerProfilePanel);
    }

    public void ShowSettings() { ShowPanel(settingsPanel); }

    public void ShowScoreHistory()
    {
        ShowPanel(scoreHistoryPanel);
    }
}