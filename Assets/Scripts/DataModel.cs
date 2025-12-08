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
    public string token_type;
    public User user;
}

[System.Serializable]
public class User
{
    public string id;
    public string email;
    public string name;
    public string role;
    public bool is_active;
    public string created_at;
    public string updated_at;
}

// Summary 요청 바디
[System.Serializable]
public class SummaryRequest
{
    public string from_date;
    public string to_date;
    public string[] asset_ids;
    public string[] source_ids;
    public string min_severity;
}

// Summary 응답
[System.Serializable]
public class SummaryResponse
{
    public string from_date;
    public string to_date;
    public int total_incidents;
    public int total_alerts;
    public SeverityCount[] incidents_by_severity;
    public SeverityCount[] alerts_by_severity;
    public TopItem[] top_sources;
    public TopItem[] top_assets;
    public IncidentSummary[] incidents;
    public AlertSummary[] alerts;
}

[System.Serializable]
public class SeverityCount
{
    public string severity;
    public int count;
}

[System.Serializable]
public class TopItem
{
    public string id;
    public string name;
    public int count;
}

[System.Serializable]
public class IncidentSummary
{
    public string id;
    public string title;
    public string severity;
    public string status;
    public string source_id;
    public string source_name;
    public AffectedAsset[] affected_assets;
    public string created_at;
}

[System.Serializable]
public class AffectedAsset
{
    public string id;
    public string name;
}

[System.Serializable]
public class AlertSummary
{
    public string id;
    public string title;
    public string severity;
    public string status;
    public string incident_id;
    public string created_at;
}

[System.Serializable]
public class ChatMessage
{
    public string role;
    public string content;
}

[System.Serializable]
public class ChatRequest
{
    public string model;
    public ChatMessage[] messages;
    // public bool stream;   // 스트리밍 미사용 시 제거해도 무방
}

[System.Serializable]
public class ChatChoice
{
    public int index;
    public ChatMessage message;
}

[System.Serializable]
public class ChatResponse
{
    public ChatChoice[] choices;
}