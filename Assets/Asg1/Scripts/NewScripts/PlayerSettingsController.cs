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
    void OnEnable() {
        int token = ++request;
        SetReady(false); backButton.interactable = true;
        status.text = "Loading settings...";
        try {
            var user = FirebaseAuth.DefaultInstance.CurrentUser;
            if (user == null) { status.text = "Please sign in again."; return; }
            uid = user.UserId;
            settings = FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(uid).Child("settings");
            settings.GetValueAsync().ContinueWithOnMainThread(t => {
                if (!Valid(token)) return;
                if (t.IsFaulted || t.IsCanceled) { status.text = "Unable to load settings. Reopen to retry."; return; }
                music = Enabled(t.Result, "musicEnabled"); sfx = Enabled(t.Result, "sfxEnabled");
                Labels(); status.text = ""; SetReady(true);
            });
        } catch (Exception e) { Debug.LogWarning(e); status.text = "Unable to load settings."; }
    }
    void OnDisable() { request++; }
    bool Valid(int token) => this != null && isActiveAndEnabled && token == request && FirebaseAuth.DefaultInstance.CurrentUser?.UserId == uid;
    public static bool Enabled(DataSnapshot s, string key) => !(s.Child(key).Value is bool b) || b;
    void SetReady(bool value) { ready = value; musicButton.interactable = sfxButton.interactable = saveButton.interactable = value; }
    void Labels() { musicLabel.text = "Background Music: " + (music ? "On" : "Off"); sfxLabel.text = "Sound Effects: " + (sfx ? "On" : "Off"); }
    public void ToggleMusic() { if (ready) { music = !music; Labels(); status.text = "Unsaved changes"; } }
    public void ToggleSfx() { if (ready) { sfx = !sfx; Labels(); status.text = "Unsaved changes"; } }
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
