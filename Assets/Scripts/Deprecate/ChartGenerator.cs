using UnityEngine;
using UnityEngine.UI;
using System;

public class ChartGenerator : MonoBehaviour
{
    [Header("Chart Container")]
    [SerializeField] private RectTransform chartContainer;
    [SerializeField] private Camera chartCamera;

    [Header("Chart Prefabs (Optional)")]
    [SerializeField] private GameObject barPrefab;

    private SecurityData securityData;
    private Font defaultFont;
    void Awake()
    {
        // 기본 폰트 로드
        defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (defaultFont == null)
        {
            Debug.LogWarning("LegacyRuntime.ttf를 찾을 수 없습니다. Arial.ttf 시도...");
            defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
    public byte[] GenerateCharts(string jsonData)
    {
        // 기존 차트 삭제
        ClearCharts();

        // JSON 파싱
        securityData = JsonUtility.FromJson<SecurityData>(jsonData);

        // 차트 생성
        CreateSeverityChart(securityData.incidents_by_severity);
        CreateAssetChart(securityData.top_assets);
        CreateSourceChart(securityData.top_sources);

        // 렌더링 대기
        Canvas.ForceUpdateCanvases();

        // 스크린샷 캡처 및 반환
        return CaptureChart();
    }

    private void ClearCharts()
    {
        foreach (Transform child in chartContainer)
        {
            Destroy(child.gameObject);
        }
    }

    private void CreateSeverityChart(SeverityData[] severities)
    {
        GameObject chartObj = new GameObject("SeverityChart");
        chartObj.transform.SetParent(chartContainer, false);

        RectTransform rt = chartObj.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(400, 300);
        rt.anchoredPosition = new Vector2(-350, 200);

        // 제목
        CreateChartTitle(chartObj.transform, "심각도별 사건 분포", new Vector2(0, 170));

        for (int i = 0; i < severities.Length; i++)
        {
            GameObject bar = new GameObject($"Bar_{severities[i].severity}");
            bar.transform.SetParent(chartObj.transform, false);

            Image img = bar.AddComponent<Image>();
            RectTransform barRt = bar.GetComponent<RectTransform>();

            float height = severities[i].count * 60f;
            barRt.sizeDelta = new Vector2(70, height);
            barRt.anchoredPosition = new Vector2(i * 120 - 120, height / 2);

            // 색상
            img.color = severities[i].severity == "CRITICAL" ? new Color(1f, 0.2f, 0.2f) :
                       severities[i].severity == "HIGH" ? new Color(1f, 0.6f, 0f) :
                       new Color(1f, 0.9f, 0.2f);

            // 라벨
            CreateBarLabel(bar.transform, $"{severities[i].severity}\n{severities[i].count}건",
                          new Vector2(0, -height / 2 - 30));
        }
    }

    private void CreateAssetChart(AssetData[] assets)
    {
        GameObject chartObj = new GameObject("AssetChart");
        chartObj.transform.SetParent(chartContainer, false);

        RectTransform rt = chartObj.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(400, 250);
        rt.anchoredPosition = new Vector2(350, 200);

        // 제목
        CreateChartTitle(chartObj.transform, "영향받은 자산", new Vector2(0, 140));

        for (int i = 0; i < assets.Length; i++)
        {
            GameObject bar = new GameObject($"Bar_{assets[i].name}");
            bar.transform.SetParent(chartObj.transform, false);

            Image img = bar.AddComponent<Image>();
            RectTransform barRt = bar.GetComponent<RectTransform>();

            float width = assets[i].count * 120f;
            barRt.sizeDelta = new Vector2(width, 50);
            barRt.anchoredPosition = new Vector2(width / 2 - 150, -i * 70 + 30);

            img.color = new Color(0.3f, 0.6f, 1f);

            // 라벨
            CreateBarLabel(bar.transform, $"{assets[i].name}: {assets[i].count}건",
                          new Vector2(10, 0), TextAnchor.MiddleLeft);
        }
    }

    private void CreateSourceChart(SourceData[] sources)
    {
        GameObject chartObj = new GameObject("SourceChart");
        chartObj.transform.SetParent(chartContainer, false);

        RectTransform rt = chartObj.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(700, 250);
        rt.anchoredPosition = new Vector2(0, -230);

        // 제목
        CreateChartTitle(chartObj.transform, "유출 출처 분포", new Vector2(0, 140));

        int total = 0;
        foreach (var source in sources) total += source.count;

        for (int i = 0; i < sources.Length; i++)
        {
            GameObject bar = new GameObject($"Bar_{sources[i].name}");
            bar.transform.SetParent(chartObj.transform, false);

            Image img = bar.AddComponent<Image>();
            RectTransform barRt = bar.GetComponent<RectTransform>();

            float percentage = (float)sources[i].count / total * 100f;
            float width = sources[i].count * 150f;
            barRt.sizeDelta = new Vector2(width, 50);
            barRt.anchoredPosition = new Vector2(width / 2 - 250, -i * 70 + 30);

            img.color = i == 0 ? new Color(0.9f, 0.3f, 0.3f) : new Color(0.3f, 0.9f, 0.3f);

            // 라벨
            CreateBarLabel(bar.transform, $"{sources[i].name}: {sources[i].count}건 ({percentage:F1}%)",
                          new Vector2(10, 0), TextAnchor.MiddleLeft);
        }
    }

    private void CreateChartTitle(Transform parent, string title, Vector2 position)
    {
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(parent, false);

        Text titleText = titleObj.AddComponent<Text>();
        titleText.text = title;
        titleText.font = defaultFont;  // 변경
        titleText.fontSize = 20;
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = new Color(0.2f, 0.2f, 0.2f);

        RectTransform rt = titleObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(400, 40);
        rt.anchoredPosition = position;
    }

    private void CreateBarLabel(Transform parent, string text, Vector2 position,
                                 TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        GameObject label = new GameObject("Label");
        label.transform.SetParent(parent, false);

        Text labelText = label.AddComponent<Text>();
        labelText.text = text;
        labelText.font = defaultFont;  // 변경
        labelText.fontSize = 14;
        labelText.alignment = alignment;
        labelText.color = alignment == TextAnchor.MiddleLeft ? Color.white : Color.black;

        RectTransform rt = label.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(200, 50);
        rt.anchoredPosition = position;
    }
    private byte[] CaptureChart()
    {
        RenderTexture rt = new RenderTexture(1400, 900, 24);
        chartCamera.targetTexture = rt;
        chartCamera.Render();

        RenderTexture.active = rt;
        Texture2D screenshot = new Texture2D(1400, 900, TextureFormat.RGB24, false);
        screenshot.ReadPixels(new Rect(0, 0, 1400, 900), 0, 0);
        screenshot.Apply();

        chartCamera.targetTexture = null;
        RenderTexture.active = null;
        Destroy(rt);

        byte[] bytes = screenshot.EncodeToPNG();
        Destroy(screenshot);

        return bytes;
    }

    // 데이터 클래스
    [Serializable]
    public class SecurityData
    {
        public SeverityData[] incidents_by_severity;
        public AssetData[] top_assets;
        public SourceData[] top_sources;
    }

    [Serializable]
    public class SeverityData
    {
        public string severity;
        public int count;
    }

    [Serializable]
    public class AssetData
    {
        public string id;
        public string name;
        public int count;
    }

    [Serializable]
    public class SourceData
    {
        public string id;
        public string name;
        public int count;
    }
}