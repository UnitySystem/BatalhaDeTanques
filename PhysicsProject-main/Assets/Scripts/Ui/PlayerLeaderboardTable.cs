using System.Threading.Tasks;
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Models;
using UnityEngine;
using UnityEngine.UI;

public class PlayerLeaderboardTable : MonoBehaviour
{
    [SerializeField] private string leaderboardId = "tank-kills";
    [SerializeField] private TMP_FontAsset fontAsset;
    [SerializeField, Range(1, 10)] private int entryLimit = 10;

    private TMP_Text statusText;
    private Transform rowsParent;

    private async void Start()
    {
        CreateTable();
        statusText.text = $"Sua pontuação nesta partida: {StateGameplay.LastMatchScore} pontos\nCarregando classificação...";

        try
        {
            await EnsureAuthenticatedAsync();
            LeaderboardScoresPage scores = await LeaderboardsService.Instance.GetScoresAsync(
                leaderboardId,
                new GetScoresOptions { Limit = entryLimit });

            DisplayScores(scores);
        }
        catch (AuthenticationException exception)
        {
            Debug.LogException(exception, this);
            statusText.text = "Não foi possível autenticar para carregar a classificação.";
        }
        catch (RequestFailedException exception)
        {
            Debug.LogException(exception, this);
            statusText.text = "Não foi possível carregar a classificação. Verifique a configuração do leaderboard.";
        }
    }

    private void CreateTable()
    {
        GameObject canvasObject = new GameObject("Leaderboard Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 1;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject panelObject = new GameObject("Leaderboard Panel", typeof(RectTransform), typeof(Image));
        RectTransform panel = panelObject.GetComponent<RectTransform>();
        panel.SetParent(canvas.transform, false);
        panel.anchorMin = new Vector2(0.5f, 0.5f);
        panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.anchoredPosition = Vector2.zero;
        panel.sizeDelta = new Vector2(540f, 480f);
        Image background = panelObject.GetComponent<Image>();
        background.color = new Color(0.035f, 0.07f, 0.11f, 0.95f);
        background.raycastTarget = false;

        CreateText(panel, "Leaderboard Title", "CLASSIFICACAO", new Vector2(20f, -18f),
            new Vector2(500f, 42f), 32f, TextAlignmentOptions.Center, new Color(0.35f, 0.85f, 1f));

        statusText = CreateText(panel, "Match Score", string.Empty, new Vector2(20f, -65f),
            new Vector2(500f, 58f), 22f, TextAlignmentOptions.Center, Color.white);

        CreateText(panel, "Rank Header", "#", new Vector2(20f, -132f),
            new Vector2(48f, 30f), 20f, TextAlignmentOptions.Left, new Color(0.65f, 0.75f, 0.82f));
        CreateText(panel, "Player Header", "JOGADOR", new Vector2(78f, -132f),
            new Vector2(300f, 30f), 20f, TextAlignmentOptions.Left, new Color(0.65f, 0.75f, 0.82f));
        CreateText(panel, "Points Header", "PONTOS", new Vector2(395f, -132f),
            new Vector2(120f, 30f), 20f, TextAlignmentOptions.Right, new Color(0.65f, 0.75f, 0.82f));

        GameObject rowsObject = new GameObject("Leaderboard Rows", typeof(RectTransform));
        RectTransform rowsRect = rowsObject.GetComponent<RectTransform>();
        rowsRect.SetParent(panel, false);
        rowsRect.anchorMin = new Vector2(0f, 1f);
        rowsRect.anchorMax = new Vector2(0f, 1f);
        rowsRect.pivot = new Vector2(0f, 1f);
        rowsRect.anchoredPosition = new Vector2(20f, -168f);
        rowsRect.sizeDelta = new Vector2(500f, 290f);
        rowsParent = rowsRect;
    }

    private void DisplayScores(LeaderboardScoresPage scores)
    {
        if (scores.Results == null || scores.Results.Count == 0)
        {
            statusText.text = $"Sua pontuação nesta partida: {StateGameplay.LastMatchScore} pontos\nAinda não há jogadores classificados.";
            return;
        }

        statusText.text = $"Sua pontuação nesta partida: {StateGameplay.LastMatchScore} pontos";

        for (int i = 0; i < scores.Results.Count; i++)
        {
            LeaderboardEntry entry = scores.Results[i];
            float y = -i * 29f;
            string playerName = string.IsNullOrWhiteSpace(entry.PlayerName) ? "Jogador" : entry.PlayerName;

            CreateText(rowsParent, $"Rank {i + 1}", entry.Rank.ToString(), new Vector2(0f, y),
                new Vector2(48f, 28f), 20f, TextAlignmentOptions.Left, Color.white);
            CreateText(rowsParent, $"Player {i + 1}", playerName, new Vector2(58f, y),
                new Vector2(300f, 28f), 20f, TextAlignmentOptions.Left, Color.white);
            CreateText(rowsParent, $"Score {i + 1}", $"{entry.Score:0}", new Vector2(375f, y),
                new Vector2(120f, 28f), 20f, TextAlignmentOptions.Right, new Color(0.45f, 1f, 0.65f));
        }
    }

    private TMP_Text CreateText(
        Transform parent,
        string objectName,
        string text,
        Vector2 position,
        Vector2 size,
        float fontSize,
        TextAlignmentOptions alignment,
        Color color)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        TMP_Text label = textObject.GetComponent<TMP_Text>();
        label.font = fontAsset != null ? fontAsset : TMP_Settings.defaultFontAsset;
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = alignment;
        label.enableWordWrapping = false;
        label.raycastTarget = false;
        return label;
    }

    private static async Task EnsureAuthenticatedAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync();
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }
}
