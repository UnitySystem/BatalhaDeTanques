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
    [SerializeField] private TMP_InputField nicknameInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private TMP_InputField confirmPasswordInput;
    [SerializeField] private TMP_Text statusText;

    [Header("Cena")]
    [SerializeField] private string gameplaySceneName = "Gameplay";
    [SerializeField] private string createAccountSceneName = "CenaMenuCriarConta";
    [SerializeField] private string initialSceneName = "CenaMenuInicial";

    private bool isBusy;

    public void OpenCreateAccountScene()
    {
        SceneManager.LoadScene(createAccountSceneName);
    }

    public void CancelCreateAccount()
    {
        SceneManager.LoadScene(initialSceneName);
    }

    public async void SignInAsGuest()
    {
        await RunAuthenticationAsync(async () =>
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            await EnsurePlayerNameAsync();
        });
    }

    public async void SignInWithNicknameAndPassword()
    {
        if (!TryGetCredentials(out string nickname, out string password))
        {
            return;
        }

        await RunAuthenticationAsync(() =>
            AuthenticationService.Instance.SignInWithUsernamePasswordAsync(nickname, password));
    }

    public async void SignUpWithNicknameAndPassword()
    {
        if (!TryGetCredentials(out string nickname, out string password))
        {
            return;
        }

        if (confirmPasswordInput == null)
        {
            SetStatus("Configure o campo de confirmação de senha no Inspector.");
            return;
        }

        if (password != confirmPasswordInput.text)
        {
            SetStatus("A confirmação da senha não corresponde.");
            return;
        }

        if (!IsPasswordValid(password))
        {
            SetStatus("A senha deve ter 8 a 30 caracteres e incluir letra maiúscula, letra minúscula, número e símbolo.");
            return;
        }

        await RunAuthenticationAsync(async () =>
        {
            await AuthenticationService.Instance.SignUpWithUsernamePasswordAsync(nickname, password);
            await AuthenticationService.Instance.UpdatePlayerNameAsync(nickname);
        }, initialSceneName);
    }

    private async Task RunAuthenticationAsync(Func<Task> authenticationAction, string successSceneName = null)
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

            IAuthenticationService authentication = AuthenticationService.Instance;
            if (authentication.IsSignedIn)
            {
                authentication.SignOut(true);
            }

            await authenticationAction();

            authentication = AuthenticationService.Instance;
            SetStatus($"Login concluído | ID: {authentication.PlayerId}");
            SceneManager.LoadScene(successSceneName ?? gameplaySceneName);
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

    private static bool IsPasswordValid(string password)
    {
        if (password.Length < 8 || password.Length > 30)
        {
            return false;
        }

        bool hasUppercase = false;
        bool hasLowercase = false;
        bool hasDigit = false;
        bool hasSymbol = false;

        foreach (char character in password)
        {
            if (char.IsUpper(character))
            {
                hasUppercase = true;
            }
            else if (char.IsLower(character))
            {
                hasLowercase = true;
            }
            else if (char.IsDigit(character))
            {
                hasDigit = true;
            }
            else if (!char.IsWhiteSpace(character))
            {
                hasSymbol = true;
            }
        }

        return hasUppercase && hasLowercase && hasDigit && hasSymbol;
    }

    private bool TryGetCredentials(out string nickname, out string password)
    {
        nickname = string.Empty;
        password = string.Empty;

        if (nicknameInput == null || passwordInput == null)
        {
            SetStatus("Configure os campos de nickname e senha no Inspector.");
            return false;
        }

        nickname = nicknameInput.text.Trim();
        password = passwordInput.text;

        if (string.IsNullOrWhiteSpace(nickname) || string.IsNullOrWhiteSpace(password))
        {
            SetStatus("Preencha nickname e senha.");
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
