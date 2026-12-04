using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StateGameplay : MonoBehaviour
{
    public static StateGameplay Instance;

    [SerializeField] private string killsLeaderboardId = "tank-kills";
    [SerializeField] private string deathsLeaderboardId = "tank-deaths";

    private const int KillsToWin = 4;
    private int totalTankKills;
    private int playerDeaths;
    private bool isFinishingMatch;

    public static int LastMatchScore { get; private set; }

    private void Awake()
    {
        LastMatchScore = 0;

        if(Instance == null)
        {
            Instance = this;
        }
    }

    public string SceneName = "CenaVitoria";

    public void RegisterTankKill()
    {
        if (isFinishingMatch)
        {
            return;
        }

        totalTankKills++;
        if (totalTankKills >= KillsToWin)
        {
            FinishMatch(SceneName);
        }
    }

    public void RegisterPlayerDeath()
    {
        if (isFinishingMatch)
        {
            return;
        }

        playerDeaths++;
        FinishMatch("CenaDerrota");
    }

    private async void FinishMatch(string resultScene)
    {
        if (isFinishingMatch)
        {
            return;
        }

        isFinishingMatch = true;
        LastMatchScore = totalTankKills;

        try
        {
            await EnsureAuthenticatedAsync();
            await LeaderboardsService.Instance.AddPlayerScoreAsync(killsLeaderboardId, totalTankKills);
            await LeaderboardsService.Instance.AddPlayerScoreAsync(deathsLeaderboardId, playerDeaths);
        }
        catch (AuthenticationException exception)
        {
            Debug.LogException(exception);
        }
        catch (RequestFailedException exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            SceneManager.LoadScene(resultScene);
        }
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
