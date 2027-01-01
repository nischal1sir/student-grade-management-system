using Microsoft.Maui.Storage;

namespace StudentGradeManagement.Services;

public sealed class PreferenceService
{
	private const string ThemeKey = "appearance.theme";
	private const string AccentKey = "appearance.accent";
	private const string ConfirmDeleteKey = "students.confirm-delete";

	public event Action? Changed;

	public string Theme { get; private set; } = Preferences.Default.Get(ThemeKey, "light");
	public string Accent { get; private set; } = Preferences.Default.Get(AccentKey, "teal");
	public bool ConfirmBeforeDelete { get; private set; } = Preferences.Default.Get(ConfirmDeleteKey, true);

	public void SetTheme(string theme)
	{
		if (theme is not ("light" or "dark"))
		{
			throw new ArgumentOutOfRangeException(nameof(theme), "Theme must be light or dark.");
		}

		Theme = theme;
		Preferences.Default.Set(ThemeKey, theme);
		Changed?.Invoke();
	}

	public void SetAccent(string accent)
	{
		if (accent is not ("teal" or "blue" or "green"))
		{
			throw new ArgumentOutOfRangeException(nameof(accent), "Choose a supported accent color.");
		}

		Accent = accent;
		Preferences.Default.Set(AccentKey, accent);
		Changed?.Invoke();
	}

	public void SetConfirmBeforeDelete(bool value)
	{
		ConfirmBeforeDelete = value;
		Preferences.Default.Set(ConfirmDeleteKey, value);
		Changed?.Invoke();
	}
}
