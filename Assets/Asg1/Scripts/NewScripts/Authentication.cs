using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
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
    private FirebaseAuth auth;
    private bool busy;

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
            auth.SignOut(); // Explicit sign-in for this stage.
            loginStatus.text = "";
            SetBusy(false);
        });
    }

    void SetBusy(bool value)
    {
        busy = value;
        foreach (Button button in authenticationButtons)
            if (button != null) button.interactable = !value;
    }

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
            // Stage 2: retrieve profile and navigate after successful login.
        });
    }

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
