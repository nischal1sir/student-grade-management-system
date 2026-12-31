using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Maui.Storage;

namespace StudentGradeManagement.Services;

public sealed class AuthService
{
	private const string CredentialKey = "student-grade-management.credentials";
	private const int PinIterations = 210_000;
	private const int HashSize = 32;

	private sealed record Credentials(
		string PinSalt,
		string PinHash,
		string RecoverySalt,
		string RecoveryHash);

	public event Action? AuthenticationChanged;

	public bool IsAuthenticated { get; private set; }

	public async Task<bool> IsConfiguredAsync()
	{
		return await SecureStorage.Default.GetAsync(CredentialKey) is not null;
	}

	public async Task<string> ConfigureAsync(string pin)
	{
		ValidatePin(pin);
		if (await IsConfiguredAsync())
		{
			throw new InvalidOperationException("A PIN is already configured.");
		}

		var recoveryCode = Convert.ToHexString(RandomNumberGenerator.GetBytes(10));
		var credentials = CreateCredentials(pin, recoveryCode);
		await SaveCredentialsAsync(credentials);
		IsAuthenticated = true;
		AuthenticationChanged?.Invoke();
		return recoveryCode;
	}

	public async Task<bool> LoginAsync(string pin)
	{
		var credentials = await GetCredentialsAsync();
		if (credentials is null || !Verify(pin, credentials.PinSalt, credentials.PinHash))
		{
			return false;
		}

		IsAuthenticated = true;
		AuthenticationChanged?.Invoke();
		return true;
	}

	public async Task ChangePinAsync(string currentPin, string newPin)
	{
		ValidatePin(newPin);
		var credentials = await GetCredentialsAsync()
			?? throw new InvalidOperationException("No PIN has been configured.");

		if (!Verify(currentPin, credentials.PinSalt, credentials.PinHash))
		{
			throw new InvalidOperationException("The current PIN is incorrect.");
		}

		var salt = RandomNumberGenerator.GetBytes(16);
		var updated = credentials with
		{
			PinSalt = Convert.ToBase64String(salt),
			PinHash = Convert.ToBase64String(Hash(newPin, salt))
		};
		await SaveCredentialsAsync(updated);
	}

	public async Task<bool> ResetPinAsync(string recoveryCode, string newPin)
	{
		ValidatePin(newPin);
		var credentials = await GetCredentialsAsync();
		if (credentials is null || !Verify(
				recoveryCode.Trim().ToUpperInvariant(),
				credentials.RecoverySalt,
				credentials.RecoveryHash))
		{
			return false;
		}

		var salt = RandomNumberGenerator.GetBytes(16);
		var updated = credentials with
		{
			PinSalt = Convert.ToBase64String(salt),
			PinHash = Convert.ToBase64String(Hash(newPin, salt))
		};
		await SaveCredentialsAsync(updated);
		IsAuthenticated = false;
		AuthenticationChanged?.Invoke();
		return true;
	}

	public void Lock()
	{
		IsAuthenticated = false;
		AuthenticationChanged?.Invoke();
	}

	private static Credentials CreateCredentials(string pin, string recoveryCode)
	{
		var pinSalt = RandomNumberGenerator.GetBytes(16);
		var recoverySalt = RandomNumberGenerator.GetBytes(16);
		return new Credentials(
			Convert.ToBase64String(pinSalt),
			Convert.ToBase64String(Hash(pin, pinSalt)),
			Convert.ToBase64String(recoverySalt),
			Convert.ToBase64String(Hash(recoveryCode, recoverySalt)));
	}

	private static byte[] Hash(string value, byte[] salt)
	{
		return Rfc2898DeriveBytes.Pbkdf2(
			value,
			salt,
			PinIterations,
			HashAlgorithmName.SHA256,
			HashSize);
	}

	private static bool Verify(string value, string salt, string expectedHash)
	{
		try
		{
			var actualHash = Hash(value, Convert.FromBase64String(salt));
			return CryptographicOperations.FixedTimeEquals(
				actualHash,
				Convert.FromBase64String(expectedHash));
		}
		catch (FormatException)
		{
			return false;
		}
	}

	private static void ValidatePin(string pin)
	{
		if (pin.Length is < 4 or > 8 || pin.Any(character => !char.IsAsciiDigit(character)))
		{
			throw new InvalidOperationException("Choose a PIN with 4 to 8 digits.");
		}
	}

	private static async Task<Credentials?> GetCredentialsAsync()
	{
		var json = await SecureStorage.Default.GetAsync(CredentialKey);
		return json is null ? null : JsonSerializer.Deserialize<Credentials>(json);
	}

	private static Task SaveCredentialsAsync(Credentials credentials)
	{
		return SecureStorage.Default.SetAsync(CredentialKey, JsonSerializer.Serialize(credentials));
	}
}
