using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

public static class AccountService
{
    public static string Username { get; private set; }
    public static string PlayerId => AuthenticationService.Instance.PlayerId;
    public static bool SignedIn =>
        UnityServices.State == ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn;

    // Display name others see (UGS player name minus its #1234 tag); the login username never changes.
    public static string Name => FriendsHub.MyTag is { } t && t.IndexOf('#') > 0 ? t[..t.IndexOf('#')] : Username;

    public static string ValidateName(string name)
    {
        if (name.Length < 3 || name.Length > 20) return "Name must be 3-20 characters.";
        if (!name.All(c => char.IsLetterOrDigit(c) || "._-".Contains(c))) return "Name can only use letters, numbers and . - _";
        return null;
    }

    const string RememberKey = "account.remember", UserKey = "account.user";
    public static bool Remember { get => PlayerPrefs.GetInt(RememberKey, 1) == 1; set => PlayerPrefs.SetInt(RememberKey, value ? 1 : 0); }
    public static string LastUser => PlayerPrefs.GetString(UserKey, "");

    // Remember me: UGS caches a session token (never the password); anonymous sign-in with it restores that account.
    public static async Task<bool> Resume()
    {
        await Init();
        var auth = AuthenticationService.Instance;
        if (!auth.SessionTokenExists) return false;
        if (!Remember || LastUser == "") { auth.ClearSessionToken(); return false; }
        try
        {
            await auth.SignInAnonymouslyAsync();
            if ((await auth.GetPlayerInfoAsync()).Username == null) throw new System.Exception("session did not restore a username account");
            Username = LastUser;
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Account] resume failed: " + e.Message);
            if (auth.IsSignedIn) auth.SignOut(true); else auth.ClearSessionToken();
            return false;
        }
    }

    public static async Task SignIn(string user, string pass)
    {
        await Init();
        await AuthenticationService.Instance.SignInWithUsernamePasswordAsync(user, Salted(pass));
        Username = user;
        PlayerPrefs.SetString(UserKey, user);
    }

    public static async Task SignUp(string user, string pass)
    {
        await Init();
        await AuthenticationService.Instance.SignUpWithUsernamePasswordAsync(user, Salted(pass));
        Username = user;
        PlayerPrefs.SetString(UserKey, user);
    }

    public static async Task<System.DateTime?> MemberSince() =>
        (await AuthenticationService.Instance.GetPlayerInfoAsync()).CreatedAt;

    public static void SignOut()
    {
        AuthenticationService.Instance.SignOut(true);
        Username = null;
        PlayerPrefs.DeleteKey(UserKey);
    }

    public static string Validate(string user, string pass, bool signUp)
    {
        if (user.Length < 3 || user.Length > 20) return "Username must be 3-20 characters.";
        if (!user.All(c => char.IsLetterOrDigit(c) || ".-@_".Contains(c)))
            return "Username can only use letters, numbers and . - @ _";
        if (pass.Length == 0) return "Enter a password.";
        if (!signUp) return null;
        if (pass.Length < 8 || pass.Length > 26) return "Password must be 8-26 characters.";
        return null;
    }

    static string Salted(string pass) => pass + "Aa1!";

    static async Task Init()
    {
        if (UnityServices.State == ServicesInitializationState.Uninitialized)
            await UnityServices.InitializeAsync();
    }
}
