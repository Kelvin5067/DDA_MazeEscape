using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Database;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Firebase.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Authentication : MonoBehaviour
{
    public MenuNavigation navigation;
    public TMP_InputField loginEmail, loginPassword, signupEmail, signupPassword, confirmPassword, resetEmail;
    public TMP_Text loginStatus, signupStatus, resetStatus;
    public Button[] authenticationButtons;
    public TMP_InputField usernameInput;
    public TMP_Text usernameStatus;
    public Button usernameContinueButton;
    private FirebaseAuth auth;
    private DatabaseReference database;
    private bool busy;
    // Initialize Firebase Authentication and Realtime Database before allowing user interaction.
    void Start()
    {
        SetBusy(true);
        loginStatus.text = "Connecting to Firebase...";
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            if (this == null) return;
            if (task.IsCanceled || task.IsFaulted || task.Result != DependencyStatus.Available)
            {
                loginStatus.text = "Firebase unavailable. Please restart the game.";
                return;
            }
            auth = FirebaseAuth.DefaultInstance;
            database = FirebaseDatabase.DefaultInstance.RootReference;
            auth.SignOut(); // Explicit sign-in for this stage.
            loginStatus.text = "";
            SetBusy(false);
        });
    }
    // Disable buttons while a Firebase request is being processed to prevent repeated submissions.
    void SetBusy(bool value)
    {
        busy = value;
        if (usernameContinueButton != null) usernameContinueButton.interactable = !value;
        foreach (Button button in authenticationButtons)
            if (button != null) button.interactable = !value;
    }
    // Validate email and password inputs before submitting authentication requests.
    bool CheckInputs(string email, string password, TMP_Text status, bool registering)
    {
        status.text = "";
        if (string.IsNullOrWhiteSpace(email) || !email.Contains("@"))
            status.text = "Please enter a valid email address.";
        else if (string.IsNullOrEmpty(password))
            status.text = "Please enter your password.";
        else if (registering && password.Length < 8)
            status.text = "Password must contain at least 8 characters.";
        return status.text == "";
    }
    // Register a new account using Firebase Authentication and return the user to the login panel.
    public void SignUp()
    {
        if (busy || auth == null) return;
        string email = signupEmail.text.Trim();
        string password = signupPassword.text;
        if (!CheckInputs(email, password, signupStatus, true)) return;
        if (password != confirmPassword.text)
        {
            signupStatus.text = "Passwords do not match.";
            return;
        }
        SetBusy(true);
        signupStatus.text = "Creating account...";
        auth.CreateUserWithEmailAndPasswordAsync(email, password).ContinueWithOnMainThread(task =>
        {
            if (this == null) return;
            SetBusy(false);
            if (ShowFailure(task, signupStatus)) return;
            auth.SignOut();
            signupPassword.text = confirmPassword.text = "";
            signupStatus.text = "";
            loginEmail.text = email;
            loginPassword.text = "";
            navigation.ShowSignIn();
            loginStatus.text = "Account created. Please sign in.";
        });
    }
    // Authenticate the user with their email and password before loading their player profile.
    public void Login()
    {
        if (busy || auth == null) return;
        string email = loginEmail.text.Trim();
        if (!CheckInputs(email, loginPassword.text, loginStatus, false)) return;
        SetBusy(true);
        loginStatus.text = "Signing in...";
        auth.SignInWithEmailAndPasswordAsync(email, loginPassword.text).ContinueWithOnMainThread(task =>
        {
            if (this == null) return;
            SetBusy(false);
            if (ShowFailure(task, loginStatus)) return;
            loginPassword.text = "";
            loginStatus.text = "Sign in successful!";
            LoadProfile();
        });
    }
    // Retrieve the player profile using the authenticated user's unique ID.
    // New players must create a username before accessing the main menu.
    void LoadProfile()
    {
        if (auth.CurrentUser == null) return;
        SetBusy(true);
        loginStatus.text = "Loading player profile...";
        database.Child("players").Child(auth.CurrentUser.UserId).GetValueAsync().ContinueWithOnMainThread(task =>
        {
            if (this == null) return;
            SetBusy(false);
            if (task.IsFaulted || task.IsCanceled)
            {
                auth.SignOut();
                loginStatus.text = "Could not load profile. Please sign in again.";
                return;
            }
            if (task.Result.Child("username").Exists)
                OpenMainMenu();
            else
            {
                usernameStatus.text = "";
                navigation.ShowCreateUsername();
            }
        });
    }
    // Validate the username format and check its availability in the Realtime Database.
    public void CreateUsername()
    {
        if (busy || auth == null || auth.CurrentUser == null) return;
        string username = usernameInput.text.Trim();
        if (!Regex.IsMatch(username, @"^[A-Za-z0-9_]{3,20}$"))
        {
            usernameStatus.text = "Use 3–20 letters, numbers or underscores.";
            return;
        }
        // Convert the username to lowercase to prevent duplicate usernames with different capitalization.
        string key = username.ToLowerInvariant();
        string uid = auth.CurrentUser.UserId;
        string email = auth.CurrentUser.Email;
        SetBusy(true);
        usernameStatus.text = "Checking username...";
        database.Child("usernames").Child(key).GetValueAsync().ContinueWithOnMainThread(check =>
        {
            if (this == null) return;
            if (check.IsFaulted || check.IsCanceled)
            {
                SetBusy(false);
                usernameStatus.text = "Could not check username. Please try again.";
                return;
            }
            if (check.Result.Exists)
            {
                SetBusy(false);
                usernameStatus.text = "Username already taken.";
                return;
            }
            // Initialize a new player profile with default audio settings, scores and gameplay statistics.
            var profile = new Dictionary<string, object>
            {
                { "username", username }, { "email", email },
                { "settings", new Dictionary<string, object> { { "musicEnabled", true }, { "sfxEnabled", true } } },
                { "currentScore", 0 }, { "highestScore", 0 }, { "latestScore", 0 },
                { "totalAttempts", 0 }, { "successfulAttempts", 0 }, { "failedAttempts", 0 }
            };
            // Save the player profile and username mapping together using a single database update.
            var updates = new Dictionary<string, object>
            {
                { "players/" + uid, profile }, { "usernames/" + key, uid }
            };
            database.UpdateChildrenAsync(updates).ContinueWithOnMainThread(save =>
            {
                if (this == null) return;
                SetBusy(false);
                if (save.IsFaulted || save.IsCanceled)
                {
                    usernameStatus.text = "Could not save profile. Username may be taken. Try again.";
                    return;
                }
                OpenMainMenu();
            });
        });
    }
    // Check whether the main menu scene is available before loading it.
    void OpenMainMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded("MainMenuScene"))
        {
            loginStatus.text = usernameStatus.text = "Main menu scene is not in the build list.";
            return;
        }
        SceneManager.LoadScene("MainMenuScene");
    }
    // Send a password reset link to the user's email address through Firebase Authentication.
    public void ForgotPassword()
    {
        if (busy || auth == null) return;
        string email = resetEmail.text.Trim();
        if (string.IsNullOrWhiteSpace(email) || !email.Contains("@"))
        {
            resetStatus.text = "Please enter a valid email address.";
            return;
        }
        SetBusy(true);
        resetStatus.text = "Sending reset link...";
        auth.SendPasswordResetEmailAsync(email).ContinueWithOnMainThread(task =>
        {
            if (this == null) return;
            SetBusy(false);
            if (ShowFailure(task, resetStatus, true)) return;
            resetStatus.text = "If an account exists, check your email for a reset link.";
        });
    }
    // Convert Firebase authentication errors into user-friendly messages and log technical errors in the Unity Console.
    bool ShowFailure(Task task, TMP_Text status, bool resetting = false)
    {
        if (task.IsCanceled) { status.text = "Request cancelled. Please try again."; return true; }
        if (!task.IsFaulted) return false;
        var exception = task.Exception.GetBaseException() as FirebaseException;
        string code = exception == null ? "" : ((AuthError)exception.ErrorCode).ToString();
        switch (code)
        {
            case "InvalidEmail": status.text = "Please enter a valid email address."; break;
            case "EmailAlreadyInUse": status.text = "This email is already registered."; break;
            case "WeakPassword": status.text = "Please choose a stronger password."; break;
            case "UserNotFound":
                status.text = resetting ? "If an account exists, check your email for a reset link." : "Incorrect email or password."; break;
            case "WrongPassword": case "InvalidCredential": case "InvalidLoginCredentials": status.text = "Incorrect email or password."; break;
            case "NetworkRequestFailed": status.text = "Connection failed. Check your internet and try again."; break;
            case "TooManyRequests": status.text = "Too many requests. Try again later."; break;
            case "UserDisabled": status.text = "This account is disabled."; break;
            default: status.text = "Authentication failed. Please try again."; break;
        }
        Debug.LogWarning("Firebase authentication error: " + code);
        return true;
    }
}
