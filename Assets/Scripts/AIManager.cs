using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Debug = UnityEngine.Debug;

public class AIManager : MonoBehaviour
{
    [Header("Ollama 실행 파일(.exe) 경로")]
    // StreamingAssets 에 ollama.exe 나 ollama 바이너리를 두셨다면
    // Application.streamingAssetsPath + "/ollama.exe" 처럼 설정
    public string ollamaExecutable = "ollama";

    [Header("Ollama serve 인자")]
    public string ollamaArgs = "serve";        // 최신 버전이라면 "serve --port 11435" 등

    [Header("Ollama API URL")]
    public string ollamaUrl = "http://127.0.0.1:11434/v1/chat/completions";

    [Header("UI")]
    public InputField inputField;
    public Text chatLog;

    private List<ChatMessage> _history = new List<ChatMessage>();
    private Process _ollamaProcess;

    void Start()
    {
        // 시스템 프롬프트
        _history.Add(new ChatMessage
        {
            role = "system",
            content = "You are a helpful assistant."
        });
    }

    // UI 버튼에 연결
    public void OnSendButton()
    {
        // 1) Ollama 서버가 살아 있는지 체크하고, 꺼져 있으면 켜기
        if (!IsServerRunning())
        {
            StartOllamaServer();
            // 잠시 기다렸다가 요청을 보내도록
            StartCoroutine(DelayAndSend(0.5f));
        }
        else
        {
            // 바로 채팅 요청
            StartCoroutine(SendChatRequest());
        }
    }

    IEnumerator DelayAndSend(float delay)
    {
        yield return new WaitForSeconds(delay);
        StartCoroutine(SendChatRequest());
    }

    bool IsServerRunning()
    {
        // 1) 프로세스 기반으로 체크
        if (_ollamaProcess != null && !_ollamaProcess.HasExited)
            return true;

        // 2) 또는 네트워크로 간단히 체크해볼 수도 있습니다.
        //    UnityWebRequest를 sync로 돌릴 수 없어서 여기서는 생략.
        return false;
    }

    void StartOllamaServer()
    {
        // 1) StreamingAssets 경로에 넣어둔 ollama.exe 전체 경로 조합
        string exePath = Path.Combine(Application.streamingAssetsPath, "Ollama", "ollama.exe");

        // 잘 복사됐는지 체크
        if (!File.Exists(exePath))
        {
            Debug.LogError($"[AIManager] ollama.exe not found at {exePath}");
            return;
        }

        // 2) 기존에 띄워진 프로세스가 있으면 종료
        if (_ollamaProcess != null && !_ollamaProcess.HasExited)
            _ollamaProcess.Kill();

        // 3) ProcessStartInfo 에 exePath 를 지정
        var psi = new ProcessStartInfo()
        {
            FileName = exePath,
            Arguments = "serve",   // 여기에 --port 11435 등을 붙여도 됩니다.
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(exePath)
        };

        try
        {
            _ollamaProcess = Process.Start(psi);
            _ollamaProcess.BeginOutputReadLine();
            _ollamaProcess.BeginErrorReadLine();
            Debug.Log("▶ Ollama server starting...");
        }
        catch (System.Exception ex)
        {
            Debug.LogError("Failed to start Ollama server: " + ex);
        }
    }

    IEnumerator SendChatRequest()
    {
        string userText = inputField.text;
        if (string.IsNullOrEmpty(userText)) yield break;

        // 입력된 텍스트 히스토리에 추가
        _history.Add(new ChatMessage
        {
            role = "user",
            content = userText
        });
        chatLog.text += "\n<color=blue>You:</color> " + userText;
        inputField.text = "";

        // Request DTO 생성
        var req = new ChatRequest
        {
            model = "llama2",
            messages = _history.ToArray()
        };
        string json = JsonUtility.ToJson(req);

        using (var www = new UnityWebRequest(ollamaUrl, "POST"))
        {
            www.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");

            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                // 연결 자체가 안 되면(서버가 완전히 죽었으면) 재시작하고 재요청
                if (www.error.Contains("Cannot connect"))
                {
                    UnityEngine.Debug.LogWarning("Ollama not reachable, restarting...");
                    StartOllamaServer();
                    yield return new WaitForSeconds(0.5f);
                    StartCoroutine(SendChatRequest());
                    yield break;
                }

                UnityEngine.Debug.LogError("Ollama Error: " + www.error);
                chatLog.text += "\n<color=red>Ollama Error</color>";
                yield break;
            }

            var res = JsonUtility.FromJson<ChatResponse>(www.downloadHandler.text);
            if (res.choices != null && res.choices.Length > 0)
            {
                string bot = res.choices[0].message.content.Trim();
                _history.Add(new ChatMessage { role = "assistant", content = bot });
                chatLog.text += "\n<color=green>Bot:</color> " + bot;
            }
            else
            {
                chatLog.text += "\n<color=red>No response from Ollama</color>";
            }
        }
    }

    void OnApplicationQuit()
    {
        // 앱 종료 시 ollama 서버도 종료
        if (_ollamaProcess != null && !_ollamaProcess.HasExited)
        {
            _ollamaProcess.Kill();
            _ollamaProcess = null;
        }
    }
}