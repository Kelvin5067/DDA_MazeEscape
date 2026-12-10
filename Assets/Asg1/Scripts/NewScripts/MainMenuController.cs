using Firebase;
using Firebase.Auth;
using Firebase.Database;
using Firebase.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    public TMP_Text welcome, bestScore, status, profileStatus;
    public TMP_Text username, email, highest, latest, total, successful, failed;
    public Button playButton, profileButton, historyButton, logoutButton;
    public Button settingsButton;
    private FirebaseAuth auth;
    private bool ready;
    void Start()
    {
        SetReady(false);
        status.text = "Loading player profile...";
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(t => {
            if (this == null) return;
            if (t.IsCanceled || t.IsFaulted || t.Result != DependencyStatus.Available) { Error("Firebase unavailable. Please restart."); return; }
            auth = FirebaseAuth.DefaultInstance;
            logoutButton.interactable = true;
            var user = auth.CurrentUser;
            if (user == null) { GoSignIn(); return; }
            FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(user.UserId).GetValueAsync().ContinueWithOnMainThread(read => {
                if (this == null) return;
                if (auth.CurrentUser == null || auth.CurrentUser.UserId != user.UserId) { GoSignIn(); return; }
                if (read.IsCanceled || read.IsFaulted) { Error("Could not load profile. Log out and try again."); return; }
                var s = read.Result;
                if (!s.Child("username").Exists) { Logout(); return; }
                string name = Value(s,"username","Player");
                welcome.text = "Welcome, " + name;
                bestScore.text = "Highest score: " + Value(s,"highestScore","0");
                username.text = "Username: " + name;
                email.text = "Email: " + user.Email;
                highest.text = "Highest Score: " + Value(s,"highestScore","0");
                latest.text = "Latest Score: " + Value(s,"latestScore","0");
                total.text = "Total Attempts: " + Value(s,"totalAttempts","0");
                successful.text = "Successful Attempts: " + Value(s,"successfulAttempts","0");
                failed.text = "Failed Attempts: " + Value(s,"failedAttempts","0");
                status.text = profileStatus.text = "";
                SetReady(true);
            });
        });
    }
    string Value(DataSnapshot s,string key,string fallback) => s.Child(key).Value?.ToString() ?? fallback;
    void SetReady(bool value) { ready = value; playButton.interactable = profileButton.interactable = historyButton.interactable = value; logoutButton.interactable = auth != null; if (settingsButton != null) settingsButton.interactable = value; }
    void Error(string message) { SetReady(false); status.text = profileStatus.text = message; }
    public void PlayMaze() { if (!ready || auth == null || auth.CurrentUser == null) return; if (!Application.CanStreamedLevelBeLoaded("Asg1")) { status.text = "Maze scene is not in the build list."; return; } SceneManager.LoadScene("Asg1"); }
    public void Logout() { if (auth != null) auth.SignOut(); GoSignIn(); }
    void GoSignIn() { if (Application.CanStreamedLevelBeLoaded("AuthenticationScene")) SceneManager.LoadScene("AuthenticationScene"); else Error("Authentication scene is missing from build list."); }
    public void ExitGame() { Application.Quit(); }
}
