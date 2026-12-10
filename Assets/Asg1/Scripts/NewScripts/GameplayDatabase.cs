using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Database;
using UnityEngine;

public class GameplayDatabase : MonoBehaviour
{
    DatabaseReference player;
    string uid;
    public string Status { get; private set; } = "Connecting to Firebase...";
    public bool Ready { get; private set; }
    public bool MusicEnabled { get; private set; } = true;
    public bool SfxEnabled { get; private set; } = true;
    public bool SameUser => uid != null && FirebaseAuth.DefaultInstance.CurrentUser?.UserId == uid;
    public async Task<bool> Initialize(GameController game, Collectible[] items)
    {
        try {
            if (await FirebaseApp.CheckAndFixDependenciesAsync() != DependencyStatus.Available) throw new Exception("Firebase unavailable");
            var user = FirebaseAuth.DefaultInstance.CurrentUser;
            if (user == null) return false;
            uid = user.UserId;
            var root = FirebaseDatabase.DefaultInstance.RootReference;
            player = root.Child("players").Child(uid);
            var profile = await player.GetValueAsync();
            if (!profile.Child("username").Exists || !SameUser) return false;
            MusicEnabled = PlayerSettingsController.Enabled(profile.Child("settings"), "musicEnabled");
            SfxEnabled = PlayerSettingsController.Enabled(profile.Child("settings"), "sfxEnabled");
            int coin = 10, crystal = 30, target = 170;
            bool fallback = false;
            try {
                var read = root.Child("collectibleSettings").GetValueAsync();
                if (await Task.WhenAny(read, Task.Delay(8000)) != read) throw new Exception("Settings timed out");
                var s = await read;
                coin = Positive(s, "coinScore"); crystal = Positive(s, "crystalScore"); target = Positive(s, "targetScore");
                if (target > Maximum(items, coin, crystal)) throw new Exception("Target exceeds maximum score");
            } catch (Exception e) { Debug.LogWarning(e.Message); coin = 10; crystal = 30; target = 170; fallback = true; }
            game.maxScore = Maximum(items, coin, crystal);
            foreach (var item in items) item.score = IsCrystal(item) ? crystal : coin;
            game.targetScore = target;
            await player.Child("currentScore").SetValueAsync(0);
            Ready = SameUser;
            Status = fallback ? "Firebase settings unavailable: using default scores." : "Firebase connected";
            return Ready;
        } catch (Exception e) { Debug.LogWarning(e); Status = "Connection failed. Return to menu and retry."; return false; }
    }
    static bool IsCrystal(Collectible item) {
        if (item.name.StartsWith("crystal", StringComparison.OrdinalIgnoreCase)) return true;
        if (item.name.StartsWith("coin", StringComparison.OrdinalIgnoreCase)) return false;
        throw new Exception("Unknown collectible: " + item.name);
    }
    static int Maximum(Collectible[] items, int coin, int crystal) { int sum = 0; foreach(var item in items) sum = checked(sum + (IsCrystal(item) ? crystal : coin)); return sum; }
    static int Positive(DataSnapshot s, string key) { if (!int.TryParse(s.Child(key).Value?.ToString(), out int n) || n <= 0 || n > 100000) throw new Exception("Invalid setting: " + key); return n; }
    public async Task SetScore(int score) { if (!SameUser) throw new Exception("Session expired"); await player.Child("currentScore").SetValueAsync(score); }
    public string NewAttemptId() => player.Child("attempts").Push().Key;
    static long Number(DataSnapshot d, string key) { return long.TryParse(d.Child(key).Value?.ToString(), out long n) ? n : 0; }
    public async Task SaveAttempt(string id, int score, int target, int max, bool success)
    {
        if (!SameUser) throw new Exception("Session expired");
        var data = await player.GetValueAsync();
        if (!SameUser || !data.Child("username").Exists) throw new Exception("Player profile unavailable");
        if (data.Child("attempts").Child(id).Exists) return;
        var updates = new Dictionary<string, object> {
            {"attempts/" + id, new Dictionary<string, object> { {"score",score}, {"targetScore",target}, {"maxScore",max}, {"result",success ? "Success" : "Failed"}, {"timestamp",ServerValue.Timestamp} }},
            {"highestScore", Math.Max(Number(data,"highestScore"),score)},
            {"latestScore", score},
            {"totalAttempts", Number(data,"totalAttempts")+1},
            {"successfulAttempts", Number(data,"successfulAttempts")+(success ? 1 : 0)},
            {"failedAttempts", Number(data,"failedAttempts")+(success ? 0 : 1)},
            {"currentScore", 0}
        };
        await player.UpdateChildrenAsync(updates);
    }
}
