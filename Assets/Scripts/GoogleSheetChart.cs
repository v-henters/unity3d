using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Text;
using Newtonsoft.Json;

public class GoogleSheetsChart : MonoBehaviour
{
    [Header("Google Apps Script Settings")]
    [SerializeField] private string webAppUrl = "https://script.google.com/macros/s/AKfycbwgFrECVWZ03cY8-AD-xesjqOQUTVqh-yzLL7MFCHaSZyMHWgrIw2Yt4V1htMqPgL_lpw/exec";

    public void SendDataToGoogleSheets(string jsonData)
    {
        StartCoroutine(SendDataCoroutine(jsonData));
    }

    private IEnumerator SendDataCoroutine(string jsonData)
    {
        Debug.Log("📊 Google Sheets로 데이터 전송 중...");

        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);

        using (UnityWebRequest request = new UnityWebRequest(webAppUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 30;

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    var response = JsonUtility.FromJson<GoogleSheetsResponse>(request.downloadHandler.text);

                    if (response.success)
                    {
                        Debug.Log($"✅ Google Sheets 차트 생성 완료!");
                        Debug.Log($"📈 차트 URL: {response.chartUrl}");
                    }
                    else
                    {
                        Debug.LogError($"❌ Google Sheets 에러: {response.error}");
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"응답 파싱 에러: {e.Message}\n응답: {request.downloadHandler.text}");
                }
            }
            else
            {
                Debug.LogError($"❌ 전송 실패: {request.error}");
            }
        }
    }

    [System.Serializable]
    public class GoogleSheetsResponse
    {
        public bool success;
        public string message;
        public string chartUrl;
        public string error;
    }
}