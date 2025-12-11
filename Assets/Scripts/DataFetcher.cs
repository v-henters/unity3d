using System.Collections;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;
using Text = UnityEngine.UI.Text;

public class DataFetcher : MonoBehaviour
{
    [Header("API URL들")]
    public string loginUrl = "http://darkintel.vhunters.com:8000/v1/auth/login";
    public string summaryUrl = "http://darkintel.vhunters.com:8000/v1/reports/summary";

    public enum ServerMode
    {
        ProductServer,
        TestServer
    }
    public ServerMode serverMode = ServerMode.ProductServer;

    [Header("UI 연결")]
    public Text statusText;

    [Header("Report Generator 연결")]
    public OllamaSecurityReportGenerator reportGenerator;

    private string _accessToken;
    private Process _nodeProcess;


    [SerializeField] private Text ramdaDataTest;

    public void OnReceiveJson(string json)//WebGL로 만들면 람다식으로 전송받는것 같음
    {
        Debug.Log("받은 JSON: " + json);
       // if (ramdaDataTest != null)
            ramdaDataTest.text = "전송됨: "+json;
        //if (serverMode == ServerMode.TestServer)
        //{
        //    summaryUrl = "http://localhost:3000/summary";
        //    StartCoroutine(TestFetchSummary(json)); 이건 여기서 요청하는거니까 이건 아님 
        //}
        //else
        //{
        //    StartCoroutine(LoginAndThenFetchSummary());
        //}
    }

    public void TestGenerate()
    {
        summaryUrl = "http://localhost:3000/summary";
        StartCoroutine(TestFetchSummary());
    }

    void OnApplicationQuit()
    {
        if (_nodeProcess != null && !_nodeProcess.HasExited)
        {
            _nodeProcess.Kill();
            _nodeProcess.WaitForExit();
        }
    }

    IEnumerator LoginAndThenFetchSummary()
    {
        statusText.text = "로그인 중...";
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
                statusText.text = "로그인 실패";
                yield break;
            }

            var loginRes = JsonUtility.FromJson<LoginResponse>(www.downloadHandler.text);
            _accessToken = loginRes.access_token;
            Debug.Log("Token: " + _accessToken);
        }

        yield return StartCoroutine(FetchSummary());
    }

    IEnumerator TestFetchSummary()
    {
        statusText.text = "테스트 서버에서 데이터 가져오는 중...";
        using (var www = UnityWebRequest.Get(summaryUrl))
        {
            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Test Summary Error: " + www.error);
                statusText.text = "테스트 데이터 로드 실패";
                yield break;
            }

            string rawResponse = www.downloadHandler.text;

            // Content-Type 확인
            string contentType = www.GetResponseHeader("Content-Type");
            Debug.Log($"Content-Type: {contentType}");

            // JSON만 추출 (HTML 태그 제거)
            string cleanJson =rawResponse;// ExtractJson(rawResponse);

            if (string.IsNullOrEmpty(cleanJson))
            {
                Debug.LogError("유효한 JSON을 찾을 수 없습니다.");
                statusText.text = "JSON 추출 실패";
                yield break;
            }

            Debug.Log("Clean JSON:\n" + cleanJson);
            statusText.text = "테스트 데이터 로드 완료";

            // Ollama 보고서 생성 호출
            reportGenerator.GenerateReport(cleanJson);
        }
    }

    private string ExtractJson(string response)
    {
        // 1. 이미 순수 JSON이면 그대로 반환
        string trimmed = response.Trim();
        if (trimmed.StartsWith("{") || trimmed.StartsWith("["))
        {
            // HTML/CSS 태그가 없는지 한번 더 확인
            if (!trimmed.Contains("<") && !trimmed.Contains(">"))
                return trimmed;
        }

        // 2. <style> 태그 제거
        response = System.Text.RegularExpressions.Regex.Replace(
            response,
            @"<style[^>]*>.*?</style>",
            "",
            System.Text.RegularExpressions.RegexOptions.Singleline |
            System.Text.RegularExpressions.RegexOptions.IgnoreCase
        );

        // 3. <script> 태그 제거
        response = System.Text.RegularExpressions.Regex.Replace(
            response,
            @"<script[^>]*>.*?</script>",
            "",
            System.Text.RegularExpressions.RegexOptions.Singleline |
            System.Text.RegularExpressions.RegexOptions.IgnoreCase
        );

        // 4. 모든 HTML 태그 제거
        response = System.Text.RegularExpressions.Regex.Replace(
            response,
            @"<[^>]+>",
            ""
        );

        // 5. JSON 객체 추출 (중괄호)
        int jsonStart = response.IndexOf("{");
        int jsonEnd = response.LastIndexOf("}");

        if (jsonStart >= 0 && jsonEnd > jsonStart)
        {
            return response.Substring(jsonStart, jsonEnd - jsonStart + 1).Trim();
        }

        // 6. JSON 배열 추출 (대괄호)
        jsonStart = response.IndexOf("[");
        jsonEnd = response.LastIndexOf("]");

        if (jsonStart >= 0 && jsonEnd > jsonStart)
        {
            return response.Substring(jsonStart, jsonEnd - jsonStart + 1).Trim();
        }

        Debug.LogError("JSON 추출 실패. 원본 응답:\n" + response);
        return null;
    }

    IEnumerator FetchSummary()
    {
        statusText.text = "Summary API 호출 중...";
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
                statusText.text = "Summary 호출 실패";
                yield break;
            }

            string rawJson = www.downloadHandler.text;
            Debug.Log("Summary JSON:\n" + rawJson);
            statusText.text = "Summary 호출 완료";

            // Ollama 보고서 생성 호출
            reportGenerator.GenerateReport(rawJson);
        }
    }

    // Login/Response DTO
    [System.Serializable]
    public class LoginRequest
    {
        public string email;
        public string password;
    }
    [System.Serializable]
    public class LoginResponse
    {
        public string access_token;
    }
    // Summary Request/Response DTO
    [System.Serializable]
    public class SummaryRequest
    {
        public string from_date;
        public string to_date;
        public string[] asset_ids;
        public string[] source_ids;
        public string min_severity;
    }
    [System.Serializable]
    public class SummaryResponse
    {
        public string from_date;
        public string to_date;
        public int total_incidents;
        public int total_alerts;
        // … 실제 필드들은 필요에 맞게 추가
    }
}