using System;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

public class UnityAuthLogin : MonoBehaviour
{
    [Header("Campos da tela")]
    [SerializeField] private TMP_InputField usernameInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private TMP_InputField nicknameInput;
    [SerializeField] private TMP_Text statusText;

    [Header("Cena")]
    [SerializeField] private string gameplaySceneName = "Gameplay";

    private bool isBusy;

    public async void SignInAsGuest()
    {
        await RunAuthenticationAsync(async () =>
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            await EnsurePlayerNameAsync();
        });
    }

    public async void SignInWithUsernameAndPassword()
    {
        if (!TryGetCredentials(out string username, out string password))
        {
            return;
        }

        await RunAuthenticationAsync(() =>
            AuthenticationService.Instance.SignInWithUsernamePasswordAsync(username, password));
    }

    public async void SignUpWithUsernameAndPassword()
    {
        if (!TryGetCredentials(out string username, out string password))
        {
            return;
        }

        if (nicknameInput == null || string.IsNullOrWhiteSpace(nicknameInput.text))
        {
            SetStatus("Informe um apelido para criar a conta.");
            return;
        }

        string nickname = nicknameInput.text.Trim();
        await RunAuthenticationAsync(async () =>
        {
            await AuthenticationService.Instance.SignUpWithUsernamePasswordAsync(username, password);
            await AuthenticationService.Instance.UpdatePlayerNameAsync(nickname);
        });
    }

    private async Task RunAuthenticationAsync(Func<Task> authenticationAction)
    {
        if (isBusy)
        {
            return;
        }

        isBusy = true;
        SetStatus("Conectando aos serviços da Unity...");

        try
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                await UnityServices.InitializeAsync();
            }

            await authenticationAction();

            IAuthenticationService authentication = AuthenticationService.Instance;
            string nickname = string.IsNullOrWhiteSpace(authentication.PlayerName)
                ? "não definido"
                : authentication.PlayerName;

            SetStatus($"Login concluído: {nickname} | ID: {authentication.PlayerId}");
            SceneManager.LoadScene(gameplaySceneName);
        }
        catch (AuthenticationException exception)
        {
            Debug.LogException(exception);
            SetStatus($"Não foi possível concluir a operação: {exception.Message}");
        }
        catch (RequestFailedException exception)
        {
            Debug.LogException(exception);
            SetStatus($"Não foi possível concluir a operação: {exception.Message}");
        }
        finally
        {
            isBusy = false;
        }
    }

    private async Task EnsurePlayerNameAsync()
    {
        IAuthenticationService authentication = AuthenticationService.Instance;
        if (string.IsNullOrWhiteSpace(authentication.PlayerName))
        {
            string playerId = authentication.PlayerId;
            string suffix = playerId.Substring(Math.Max(0, playerId.Length - 6));
            await authentication.UpdatePlayerNameAsync($"Convidado-{suffix}");
        }
    }

    private bool TryGetCredentials(out string username, out string password)
    {
        username = string.Empty;
        password = string.Empty;

        if (usernameInput == null || passwordInput == null)
        {
            SetStatus("Configure os campos de usuário e senha no Inspector.");
            return false;
        }

        username = usernameInput.text.Trim();
        password = passwordInput.text;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            SetStatus("Preencha usuário e senha.");
            return false;
        }

        return true;
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
        else
        {
            Debug.Log(message);
        }
    }
}
