namespace ChatUI.Shared.Services
{
	public interface IAuthService
	{
		Task<AuthResult> LoginAsync(string email, string password);
		Task LogoutAsync();
		Task<bool> IsAuthenticatedAsync();
		Task<string?> GetCurrentUserEmailAsync();

		Task<AuthResult> LoginMfaAsync(string userId, string code);

		Task StoreTokenAsync(string token);


	}

	public record AuthResult(bool Success, string? Error, bool MfaRequired = false, string? UserId = null);
}
