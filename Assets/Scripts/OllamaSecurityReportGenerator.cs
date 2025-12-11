using UnityEngine;
using System.Collections;
using System.Text;
using UnityEngine.Networking;
using Newtonsoft.Json;
using System;

using System.Net;
using System.Net.Mail;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.IO;
using UnityEngine.UI;

public class OllamaSecurityReportGenerator : MonoBehaviour
{
    [Header("Ollama Settings")]
    [SerializeField] private string ollamaUrl = "http://localhost:11434/api/generate";
    [SerializeField] private string modelName = "llama3.2:latest";

    [Header("UI References")]
    [SerializeField] private UnityEngine.UI.Text reportOutputText;
    [SerializeField] private UnityEngine.UI.Text promptText;

    [SerializeField] private GoogleSheetsChart googleSheetsChart;
    [SerializeField] private EmailManager emailSender;

    [SerializeField] private InputField emailInputField;

    /// <summary>
    /// 외부(DataFetcher)에서 호출할 때 JSON 문자열을 넘겨주세요.
    /// 만약 null 이면, Inspector 에 적힌 jsonData(TextArea) 를 사용합니다.
    /// </summary>
    public void GenerateReport(string jsonData)
    {
        if (string.IsNullOrEmpty(jsonData))
        {
            Debug.LogWarning("jsonData가 비어있습니다.내장 샘플 데이터를 사용합니다.");
            jsonData = "{\r\n  \"from_date\": \"2025-12-04\",\r\n  \"to_date\": \"2025-12-05\",\r\n  \"total_incidents\": 3,\r\n  \"total_alerts\": 2,\r\n  \"incidents_by_severity\": [\r\n    { \"severity\": \"CRITICAL\", \"count\": 1 },\r\n    { \"severity\": \"HIGH\",     \"count\": 1 },\r\n    { \"severity\": \"MEDIUM\",   \"count\": 1 }\r\n  ],\r\n  \"alerts_by_severity\": [\r\n    { \"severity\": \"CRITICAL\", \"count\": 1 },\r\n    { \"severity\": \"HIGH\",     \"count\": 1 }\r\n  ],\r\n  \"top_sources\": [\r\n    {\r\n      \"id\": \"11111111-1111-1111-1111-111111111111\",\r\n      \"name\": \"Darkweb Forum A\",\r\n      \"count\": 2\r\n    },\r\n    {\r\n      \"id\": \"22222222-2222-2222-2222-222222222222\",\r\n      \"name\": \"PasteSite X\",\r\n      \"count\": 1\r\n    }\r\n  ],\r\n  \"top_assets\": [\r\n    {\r\n      \"id\": \"33333333-3333-3333-3333-333333333333\",\r\n      \"name\": \"example.com\",\r\n      \"count\": 2\r\n    },\r\n    {\r\n      \"id\": \"44444444-4444-4444-4444-444444444444\",\r\n      \"name\": \"ceo@example.com\",\r\n      \"count\": 1\r\n    }\r\n  ],\r\n  \"incidents\": [\r\n    {\r\n      \"id\": \"55555555-5555-5555-5555-555555555555\",\r\n      \"title\": \"example.com DB dump leaked\",\r\n      \"severity\": \"CRITICAL\",\r\n      \"status\": \"NEW\",\r\n      \"source_id\": \"11111111-1111-1111-1111-111111111111\",\r\n      \"source_name\": \"Darkweb Forum A\",\r\n      \"affected_assets\": [\r\n        {\r\n          \"id\": \"33333333-3333-3333-3333-333333333333\",\r\n          \"name\": \"example.com\"\r\n        },\r\n        {\r\n          \"id\": \"44444444-4444-4444-4444-444444444444\",\r\n          \"name\": \"ceo@example.com\"\r\n        }\r\n      ],\r\n      \"created_at\": \"2025-12-04T10:05:00Z\"\r\n    },\r\n    {\r\n      \"id\": \"66666666-6666-6666-6666-666666666666\",\r\n      \"title\": \"API key for example.com found on PasteSite X\",\r\n      \"severity\": \"HIGH\",\r\n      \"status\": \"IN_PROGRESS\",\r\n      \"source_id\": \"22222222-2222-2222-2222-222222222222\",\r\n      \"source_name\": \"PasteSite X\",\r\n      \"affected_assets\": [\r\n        {\r\n          \"id\": \"33333333-3333-3333-3333-333333333333\",\r\n          \"name\": \"example.com\"\r\n        }\r\n      ],\r\n      \"created_at\": \"2025-12-04T12:30:00Z\"\r\n    },\r\n    {\r\n      \"id\": \"77777777-7777-7777-7777-777777777777\",\r\n      \"title\": \"Internal code snippet on GitHub repo leak\",\r\n      \"severity\": \"MEDIUM\",\r\n      \"status\": \"RESOLVED\",\r\n      \"source_id\": \"33333333-3333-3333-3333-333333333333\",\r\n      \"source_name\": \"GitHub\",\r\n      \"affected_assets\": [\r\n        {\r\n          \"id\": \"33333333-3333-3333-3333-333333333333\",\r\n          \"name\": \"example.com\"\r\n        }\r\n      ],\r\n      \"created_at\": \"2025-12-05T09:15:00Z\"\r\n    }\r\n  ],\r\n  \"alerts\": [\r\n    {\r\n      \"id\": \"88888888-8888-8888-8888-888888888888\",\r\n      \"title\": \"CRITICAL Incident: example.com DB dump leaked\",\r\n      \"severity\": \"CRITICAL\",\r\n      \"status\": \"NEW\",\r\n      \"incident_id\": \"55555555-5555-5555-5555-555555555555\",\r\n      \"created_at\": \"2025-12-04T10:10:00Z\"\r\n    },\r\n    {\r\n      \"id\": \"99999999-9999-9999-9999-999999999999\",\r\n      \"title\": \"HIGH Incident: API key for example.com found\",\r\n      \"severity\": \"HIGH\",\r\n      \"status\": \"IN_PROGRESS\",\r\n      \"incident_id\": \"66666666-6666-6666-6666-666666666666\",\r\n      \"created_at\": \"2025-12-04T12:35:00Z\"\r\n    }\r\n  ]\r\n}";
            return;
        }

        StartCoroutine(GenerateSecurityReport(jsonData));
    }

    private IEnumerator GenerateSecurityReport(string jsonInput)
    {
        if (reportOutputText != null)
            reportOutputText.text = "보고서 생성 중...";

        string prompt = CreatePrompt(jsonInput);

        var requestData = new OllamaRequest
        {
            model = modelName,
            prompt = prompt,
            stream = false,
            options = new OllamaOptions
            {
                temperature = 0.7f,
                top_p = 0.9f,
                max_tokens = 4096
            }
        };

        promptText.text = prompt;
        string jsonRequest = JsonConvert.SerializeObject(requestData);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonRequest);

        using (UnityWebRequest request = new UnityWebRequest(ollamaUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 120;

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string reportText = "";

                try
                {
                    var response = JsonConvert.DeserializeObject<OllamaResponse>(request.downloadHandler.text);
                    reportText = response.response;

                    if (reportOutputText != null)
                        reportOutputText.text = reportText;

                    Debug.Log("보고서 텍스트 생성 완료!");
                }
                catch (Exception e)
                {
                    Debug.LogError($"JSON 파싱 에러: {e.Message}");
                    if (reportOutputText != null)
                        reportOutputText.text = $"파싱 에러: {e.Message}";
                    yield break;
                }

                // 2. Google Sheets로 데이터 전송 (차트 생성)
                Debug.Log("📊 Google Sheets 차트 생성 중...");

                if (googleSheetsChart == null)
                {
                    Debug.LogError("❌ GoogleSheetsChartSender가 연결되지 않았습니다!");
                }
                else
                {
                    googleSheetsChart.SendDataToGoogleSheets(jsonInput);
                }

                yield return new WaitForSeconds(3f);  // Google Sheets 처리 대기

                // 3. 이메일 전송 (차트 없이 또는 차트 URL 포함)
                Debug.Log("📧 이메일 전송 중...");

                if (emailSender == null)
                {
                    Debug.LogError("❌ EmailManager가 연결되지 않았습니다!");
                }
                else
                {
                    // 차트 이미지 없이 전송 (또는 Google Sheets URL 포함)
                    emailSender.SendSecurityReport(reportText, null, "han4198@naver.com");
                    Debug.Log("✅ 이메일 전송 완료!");
                }
            }
            else
            {
                Debug.LogError($"Ollama API 에러: {request.error}");
                if (reportOutputText != null)
                    reportOutputText.text = $"Ollama 에러: {request.error}\n{request.downloadHandler.text}";
            }
        }
    }

    private string CreatePrompt(string jsonData)
    {
        return $@"당신은 사이버 보안 전문가입니다. 다음 JSON 데이터를 분석하여 한국어로 상세한 보안 사고 보고서를 작성해주세요.

[JSON 데이터]
{jsonData}

다음 형식으로 보고서를 작성해주세요:

# 보안 사고 보고서

## 1. 개요 (Executive Summary)
- 보고 기간:
- 총 사건 수:
- 위험도 평가:
- 주요 발견사항 요약 (3-5줄):

## 2. 사건 상세 분석

### 2.1 심각도별 분류
[incidents_by_severity 데이터 기반 분석]

### 2.2 주요 사건 상세
[각 incident에 대한 상세 설명]
- 사건명:
- 심각도:
- 유출 유형:
- 영향 범위:
- 노출된 데이터:
- 현재 상태:

## 3. 영향받은 자산 분석
[top_assets 데이터 기반]

## 4. 유출 출처 분석
[top_sources 데이터 기반, 다크웹/공개사이트 등]

## 5. 타임라인
[timeline 데이터를 시간순으로 정리]

## 6. 위협 인텔리전스
[threat_intelligence 데이터 기반]
- 공격 트렌드:
- 위협 행위자:
- 신규 위협:

## 7. 권장 조치사항

### 7.1 즉시 조치 필요 (24시간 내)
[recommendations.immediate]

### 7.2 단기 조치 (1-4주)
[recommendations.short_term]

### 7.3 장기 전략 (1-6개월)
[recommendations.long_term]

## 8. 컴플라이언스 고려사항
[alerts의 compliance_requirements 기반]

## 9. 결론 및 제안
[전체적인 평가와 우선순위 제안]

보고서는 경영진과 기술팀 모두가 이해할 수 있도록 명확하고 구체적으로 작성해줘.
전문 용어는 한국어로 번역하되, 필요시 영문 병기해줘";
    }

    [Serializable]
    public class OllamaRequest
    {
        public string model;
        public string prompt;
        public bool stream;
        public OllamaOptions options;
    }
    [Serializable]
    public class OllamaOptions
    {
        public float temperature;
        public float top_p;
        public int max_tokens;
    }
    [Serializable]
    public class OllamaResponse
    {
        public string model;
        public string created_at;
        public string response;
        public bool done;
    }

}