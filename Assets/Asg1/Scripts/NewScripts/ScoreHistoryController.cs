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
    void OnEnable() { Refresh(); }
    void OnDisable() { request++; }
    public void Refresh()
    {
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
            FirebaseDatabase.DefaultInstance.RootReference.Child("players").Child(uid).Child("attempts").GetValueAsync().ContinueWithOnMainThread(t => {
                if (this == null || token != request || !isActiveAndEnabled) return;
                if (auth.CurrentUser?.UserId != uid) { emptyState.text = "Please sign in again."; return; }
                if (t.IsFaulted || t.IsCanceled) { emptyState.text = "Unable to load history. Reopen this panel to retry."; Debug.LogWarning(t.Exception); return; }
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
    static long Number(DataSnapshot s,string key) => long.TryParse(s.Child(key).Value?.ToString(),out long n) ? n : 0;
    static string Value(DataSnapshot s,string key) => s.Child(key).Value?.ToString() ?? "—";
    void AddRow(DataSnapshot a)
    {
        string date = "Unknown date";
        try { long stamp = Number(a,"timestamp"); if (stamp > 0) date = DateTimeOffset.FromUnixTimeMilliseconds(stamp).ToLocalTime().ToString("dd MMM yyyy  HH:mm"); } catch (ArgumentOutOfRangeException) {}
        string result = Value(a,"result");
        var row = new GameObject("HistoryRow",typeof(RectTransform),typeof(Image),typeof(LayoutElement),typeof(HorizontalLayoutGroup));
        row.transform.SetParent(content,false);
        row.GetComponent<Image>().color = new Color(1,1,1,rows.Count % 2 == 0 ? .045f : .085f);
        row.GetComponent<LayoutElement>().preferredHeight = 64;
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = true;
        layout.padding = new RectOffset(8,8,4,4);
        Cell(row.transform,date, 2.2f, Color.white);
        Cell(row.transform,result, 1f,result == "Success" ? new Color(.48f,.85f,.60f) : result == "Failed" ? new Color(1f,.52f,.52f) : Color.white);
        Cell(row.transform,Value(a,"score")+" / "+Value(a,"maxScore"),1.4f,Color.white);
        rows.Add(row);
    }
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
