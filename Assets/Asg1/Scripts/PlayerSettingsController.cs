using System;
using System.Collections.Generic;
using Firebase.Auth;
using Firebase.Database;
using Firebase.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerSettingsController : MonoBehaviour
{
    public Button musicButton, sfxButton, saveButton, backButton;
    public TMP_Text musicLabel, sfxLabel, status;
    public MenuNavigation navigation;
    bool music = true, sfx = true, ready;
    int request;
    string uid;
    DatabaseReference settings;
    // Load the player's saved audio settings whenever the settings panel is opened.
    void OnEnable() {
        int token = ++request;
        SetReady(false); backButton.interactable = true;
        status.text = "Loading settings...";
        try {
            var user = FirebaseAuth.DefaultInstance.CurrentUser;
            if (user == null) { status.text = "Please sign in again."; return; }
            uid = user.UserId;
            // Retrieve audio settings from the authenticated player's database record.
            settings = FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(uid).Child("settings");
            settings.GetValueAsync().ContinueWithOnMainThread(t => {
                if (!Valid(token)) return;
                if (t.IsFaulted || t.IsCanceled) { status.text = "Unable to load settings. Reopen to retry."; return; }
                music = Enabled(t.Result, "musicEnabled"); sfx = Enabled(t.Result, "sfxEnabled");
                Labels(); status.text = ""; SetReady(true);
            });
        } catch (Exception e) { Debug.LogWarning(e); status.text = "Unable to load settings."; }
    }
    // Invalidate outdated requests and ensure database responses belong to the current user and active panel.
    void OnDisable() { request++; }
    bool Valid(int token) => this != null && isActiveAndEnabled && token == request && FirebaseAuth.DefaultInstance.CurrentUser?.UserId == uid;
    // Default audio settings to enabled if the stored value is missing or invalid.
    public static bool Enabled(DataSnapshot s, string key) => !(s.Child(key).Value is bool b) || b;
    // Enable or disable settings controls during database operations.
    void SetReady(bool value) { ready = value; musicButton.interactable = sfxButton.interactable = saveButton.interactable = value; }
    // Update the displayed music and sound effect settings.
    void Labels() { musicLabel.text = "Background Music: " + (music ? "On" : "Off"); sfxLabel.text = "Sound Effects: " + (sfx ? "On" : "Off"); }
    // Toggle audio preferences locally and indicate that the changes have not been saved.
    public void ToggleMusic() { if (ready) { music = !music; Labels(); status.text = "Unsaved changes"; } }
    public void ToggleSfx() { if (ready) { sfx = !sfx; Labels(); status.text = "Unsaved changes"; } }
    // Save both audio preferences to Firebase and display the result of the database operation.
    public void Save() {
        if (!ready || !Valid(request)) return;
        int token = request; SetReady(false); backButton.interactable = false; status.text = "Saving settings...";
        settings.UpdateChildrenAsync(new Dictionary<string, object>{{"musicEnabled",music},{"sfxEnabled",sfx}}).ContinueWithOnMainThread(t => {
            if (!Valid(token)) return;
            SetReady(true); backButton.interactable = true;
            status.text = t.IsFaulted || t.IsCanceled ? "Unable to save. Please retry." : "Settings saved.";
        });
    }
    public void Back() { navigation.ShowMainMenu(); }
}
