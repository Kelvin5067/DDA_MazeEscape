using System;
using System.Collections.Generic;
using Firebase.Auth;
using Firebase.Database;
using Firebase.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ScoreHistoryController : MonoBehaviour
{
    public RectTransform content;
    public ScrollRect scroll;
    public TMP_Text emptyState, status, headers;
    readonly List<GameObject> rows = new List<GameObject>();
    int request;
    RectTransform headerStrip;
    // Keep the score history headers aligned with the scrollable content area.
    void LateUpdate() {
        if (headerStrip == null || scroll == null || scroll.viewport == null) return;
        var corners = new Vector3[4];
        scroll.viewport.GetWorldCorners(corners);
        var parent = (RectTransform)headerStrip.parent;
        float left = parent.InverseTransformPoint(corners[0]).x + 16f;
        float right = parent.InverseTransformPoint(corners[3]).x - 16f;
        headerStrip.localPosition = new Vector3((left + right) / 2f, 0, 0);
        headerStrip.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(0, right-left));
    }
    // Dynamically create column headers for the date, result and score.
    void PrepareHeaders() {
        if (headers == null || headerStrip != null) return;
        headers.text = "";
        var obj = new GameObject("AlignedHeaders", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        headerStrip = obj.GetComponent<RectTransform>();
        headerStrip.SetParent(headers.transform, false);
        headerStrip.anchorMin = headerStrip.anchorMax = new Vector2(.5f,.5f);
        headerStrip.sizeDelta = new Vector2(0, headers.rectTransform.rect.height);
        var layout = obj.GetComponent<HorizontalLayoutGroup>();
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = true;
        var gold = new Color(.86f,.74f,.45f);
        Cell(headerStrip,"Date / Time",2.2f,gold);
        Cell(headerStrip,"Result",1f,gold);
        Cell(headerStrip,"Score / Maximum",1.4f,gold);
    }
    // Refresh score history when the panel opens and invalidate pending requests when it closes.
    void OnEnable() { Refresh(); }
    void OnDisable() { request++; }
    // Clear existing history rows and prepare the interface to load updated attempt records.
    public void Refresh()
    {
        PrepareHeaders();
        status.color = new Color(.75f,.85f,.78f);
        int token = ++request;
        foreach (var row in rows) { if (row != null) { row.SetActive(false); Destroy(row); } }
        rows.Clear();
        emptyState.gameObject.SetActive(true);
        emptyState.text = "Loading score history...";
        status.text = "";
        try {
            var auth = FirebaseAuth.DefaultInstance;
            var user = auth.CurrentUser;
            if (user == null) { emptyState.text = "Please sign in again."; return; }
            string uid = user.UserId;
            // Retrieve the score history belonging to the authenticated player.
            FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(uid).Child("attempts").GetValueAsync().ContinueWithOnMainThread(t => {
                // Ignore outdated database responses and verify that the authenticated user has not changed.
                if (this == null || token != request || !isActiveAndEnabled) return;
                if (auth.CurrentUser?.UserId != uid) { emptyState.text = "Please sign in again."; return; }
                if (t.IsFaulted || t.IsCanceled) { emptyState.text = "Unable to load history. Reopen this panel to retry."; Debug.LogWarning(t.Exception); return; }
                // Sort gameplay attempts by timestamp, displaying the most recent attempts first.
                var attempts = new List<DataSnapshot>(t.Result.Children);
                attempts.Sort((a,b) => { int c = Number(b,"timestamp").CompareTo(Number(a,"timestamp")); return c != 0 ? c : string.CompareOrdinal(b.Key,a.Key); });
                if (attempts.Count == 0) { emptyState.text = "No attempts to display yet."; return; }
                emptyState.gameObject.SetActive(false);
                foreach (var a in attempts) AddRow(a);
                status.text = "Showing " + attempts.Count + " attempt(s)";
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(content);
                scroll.verticalNormalizedPosition = 1f;
            });
        } catch (Exception e) { emptyState.text = "Unable to load history. Reopen this panel to retry."; Debug.LogWarning(e); }
    }
    // Safely retrieve numeric and text values from Firebase with fallback values.
    static long Number(DataSnapshot s,string key) => long.TryParse(s.Child(key).Value?.ToString(),out long n) ? n : 0;
    static string Value(DataSnapshot s,string key) => s.Child(key).Value?.ToString() ?? "—";
    // Dynamically generate a history row containing the local date and time, result and final score.
    // Use different text colours to distinguish successful and failed attempts.
    void AddRow(DataSnapshot a)
    {
        string date = "Unknown date";
        try { long stamp = Number(a,"timestamp"); if (stamp > 0) date = DateTimeOffset.FromUnixTimeMilliseconds(stamp).ToLocalTime().ToString("dd MMM yyyy  HH:mm"); } catch (ArgumentOutOfRangeException) {}
        string result = Value(a,"result");
        var row = new GameObject("HistoryRow",typeof(RectTransform),typeof(Image),typeof(LayoutElement),typeof(HorizontalLayoutGroup));
        row.transform.SetParent(content,false);
        row.GetComponent<Image>().color = rows.Count % 2 == 0 ? new Color(.17f,.24f,.20f) : new Color(.21f,.29f,.24f);
        row.GetComponent<LayoutElement>().preferredHeight = 64;
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = true;
        layout.padding = new RectOffset(8,8,4,4);
        layout.spacing = 0;
        Cell(row.transform,date, 2.2f, Color.white);
        Cell(row.transform,result, 1f,result == "Success" ? new Color(.48f,.85f,.60f) : result == "Failed" ? new Color(1f,.52f,.52f) : Color.white);
        Cell(row.transform,Value(a,"score")+" / "+Value(a,"maxScore"),1.4f,Color.white);
        rows.Add(row);
    }
    // Create reusable text cells with automatic sizing and proportional column widths.
    void Cell(Transform parent,string value,float weight,Color color)
    {
        var obj = new GameObject("Cell",typeof(RectTransform),typeof(TextMeshProUGUI),typeof(LayoutElement));
        obj.transform.SetParent(parent,false);
        var text = obj.GetComponent<TextMeshProUGUI>();
        text.font = emptyState.font; text.fontSize = 24; text.enableAutoSizing = true; text.fontSizeMin = 12; text.fontSizeMax = 24;
        text.alignment = TextAlignmentOptions.Center; text.color = color; text.text = value; text.raycastTarget = false;
        var le = obj.GetComponent<LayoutElement>(); le.minWidth = 0; le.preferredWidth = 0; le.flexibleWidth = weight;
    }
}
