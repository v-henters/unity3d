using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.Collections;

public class DataFetcher : MonoBehaviour
{
    [Header("API URL들")]
    public string loginUrl = "http://darkintel.vhunters.com:8000/v1/auth/login";
    public string summaryUrl = "http://darkintel.vhunters.com:8000/v1/reports/summary";

    [Header("UI 연결")]
    public Text reportText;

    private string _accessToken;

    void Start()
    {
        StartCoroutine(LoginAndThenFetchSummary());
    }

    IEnumerator LoginAndThenFetchSummary()
    {
        // 1) 로그인
        var lr = new LoginRequest
        {
            email = "admin@test.com",
            password = "admin0712!@#"
        };
        string loginJson = JsonUtility.ToJson(lr);

        using (var www = new UnityWebRequest(loginUrl, "POST"))
        {
            www.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(loginJson));
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");

            yield return www.SendWebRequest();
            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Login Error: " + www.error);
                reportText.text = "Login failed";
                yield break;
            }

            var loginRes = JsonUtility.FromJson<LoginResponse>(www.downloadHandler.text);
            _accessToken = loginRes.access_token;
            Debug.Log("Token: " + _accessToken);
        }

        // 2) Summary 호출
        yield return StartCoroutine(FetchSummary());
    }

    IEnumerator FetchSummary()
    {
        var req = new SummaryRequest
        {
            from_date = "2025-12-04",
            to_date = "2025-12-04",
            asset_ids = new string[] { "3fa85f64-5717-4562-b3fc-2c963f66afa6" },
            source_ids = new string[] { "3fa85f64-5717-4562-b3fc-2c963f66afa6" },
            min_severity = "string"
        };
        string jsonBody = JsonUtility.ToJson(req);

        using (var www = new UnityWebRequest(summaryUrl, "POST"))
        {
            www.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(jsonBody));
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");
            www.SetRequestHeader("Authorization", "Bearer " + _accessToken);

            yield return www.SendWebRequest();
            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Summary Error: " + www.error);
                reportText.text = "Summary failed";
                yield break;
            }
            Debug.Log(www.downloadHandler.text);
            var summaryRes = JsonUtility.FromJson<SummaryResponse>(www.downloadHandler.text);
            reportText.text = FormatSummary(summaryRes);
        }
    }

    string FormatSummary(SummaryResponse r)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"기간: {r.from_date} ~ {r.to_date}");
        sb.AppendLine($"총 Incidents: {r.total_incidents}, Alerts: {r.total_alerts}");
        sb.AppendLine("-- Incidents by Severity --");
        foreach (var s in r.incidents_by_severity)
            sb.AppendLine($"  {s.severity}: {s.count}");
        sb.AppendLine("-- Alerts by Severity --");
        foreach (var s in r.alerts_by_severity)
            sb.AppendLine($"  {s.severity}: {s.count}");
        sb.AppendLine("-- Top Sources --");
        foreach (var t in r.top_sources)
            sb.AppendLine($"  {t.name}({t.id}): {t.count}");
        sb.AppendLine("-- Top Assets --");
        foreach (var t in r.top_assets)
            sb.AppendLine($"  {t.name}({t.id}): {t.count}");
        sb.AppendLine("-- Incidents 리스트 --");
        foreach (var i in r.incidents)
            sb.AppendLine($"  [{i.created_at}] {i.title} ({i.severity}) – {i.status}");
        sb.AppendLine("-- Alerts 리스트 --");
        foreach (var a in r.alerts)
            sb.AppendLine($"  [{a.created_at}] {a.title} ({a.severity}) – Incident: {a.incident_id}");
        return sb.ToString();
    }
}