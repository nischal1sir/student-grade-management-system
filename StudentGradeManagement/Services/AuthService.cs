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
		string RecoveryHash)
	{
		public string Username { get; init; } = "teacher";
		public string? PasswordSalt { get; init; }
		public string? PasswordHash { get; init; }
	}

	public event Action? AuthenticationChanged;

	public bool IsAuthenticated { get; private set; }

	public async Task<bool> IsConfiguredAsync()
	{
		return await SecureStorage.Default.GetAsync(CredentialKey) is not null;
	}

	public async Task<string> ConfigureAsync(string username, string password, string pin)
	{
		ValidateUsername(username);
		ValidatePassword(password);
		ValidatePin(pin);
		if (await IsConfiguredAsync())
		{
			throw new InvalidOperationException("A PIN is already configured.");
		}

		var recoveryCode = Convert.ToHexString(RandomNumberGenerator.GetBytes(10));
		var passwordSalt = RandomNumberGenerator.GetBytes(16);
		var credentials = CreateCredentials(pin, recoveryCode) with
		{
			Username = username.Trim(),
			PasswordSalt = Convert.ToBase64String(passwordSalt),
			PasswordHash = Convert.ToBase64String(Hash(password, passwordSalt))
		};
		await SaveCredentialsAsync(credentials);
		IsAuthenticated = true;
		AuthenticationChanged?.Invoke();
		return recoveryCode;
	}

	public async Task<bool> LoginWithPasswordAsync(string username, string password)
	{
		var credentials = await GetCredentialsAsync();
		if (credentials?.PasswordSalt is null
			|| credentials.PasswordHash is null
			|| !string.Equals(credentials.Username, username.Trim(), StringComparison.OrdinalIgnoreCase)
			|| !Verify(password, credentials.PasswordSalt, credentials.PasswordHash))
		{
			return false;
		}

		IsAuthenticated = true;
		AuthenticationChanged?.Invoke();
		return true;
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

	public async Task ChangePasswordAsync(string currentPassword, string newPassword)
	{
		ValidatePassword(newPassword);
		var credentials = await GetCredentialsAsync()
			?? throw new InvalidOperationException("No account has been configured.");
		if (credentials.PasswordSalt is null
			|| credentials.PasswordHash is null
			|| !Verify(currentPassword, credentials.PasswordSalt, credentials.PasswordHash))
		{
			throw new InvalidOperationException("The current password is incorrect.");
		}

		var salt = RandomNumberGenerator.GetBytes(16);
		await SaveCredentialsAsync(credentials with
		{
			PasswordSalt = Convert.ToBase64String(salt),
			PasswordHash = Convert.ToBase64String(Hash(newPassword, salt))
		});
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

	public async Task<bool> ResetCredentialsAsync(string recoveryCode, string newPassword, string newPin)
	{
		ValidatePassword(newPassword);
		ValidatePin(newPin);
		var credentials = await GetCredentialsAsync();
		if (credentials is null || !Verify(
				recoveryCode.Trim().ToUpperInvariant(),
				credentials.RecoverySalt,
				credentials.RecoveryHash))
		{
			return false;
		}

		var pinSalt = RandomNumberGenerator.GetBytes(16);
		var passwordSalt = RandomNumberGenerator.GetBytes(16);
		await SaveCredentialsAsync(credentials with
		{
			PinSalt = Convert.ToBase64String(pinSalt),
			PinHash = Convert.ToBase64String(Hash(newPin, pinSalt)),
			PasswordSalt = Convert.ToBase64String(passwordSalt),
			PasswordHash = Convert.ToBase64String(Hash(newPassword, passwordSalt))
		});
		IsAuthenticated = false;
		AuthenticationChanged?.Invoke();
		return true;
	}

	public async Task<string> GetUsernameAsync()
	{
		var credentials = await GetCredentialsAsync();
		return credentials?.Username ?? "teacher";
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

	private static void ValidateUsername(string username)
	{
		if (username.Trim().Length is < 3 or > 32
			|| username.Any(character => !char.IsLetterOrDigit(character) && character is not '_' and not '-' and not '.'))
		{
			throw new InvalidOperationException("Use a username with 3 to 32 letters, numbers, dots, dashes or underscores.");
		}
	}

	private static void ValidatePassword(string password)
	{
		if (password.Length is < 8 or > 128)
		{
			throw new InvalidOperationException("Choose a password between 8 and 128 characters.");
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
