using Microsoft.Maui.Storage;

namespace StudentGradeManagement.Services;

public sealed class PreferenceService
{
	private const string ThemeKey = "appearance.theme";
	private const string ConfirmDeleteKey = "students.confirm-delete";

	public event Action? Changed;

	public string Theme { get; private set; } = Preferences.Default.Get(ThemeKey, "light");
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

	public void SetConfirmBeforeDelete(bool value)
	{
		ConfirmBeforeDelete = value;
		Preferences.Default.Set(ConfirmDeleteKey, value);
		Changed?.Invoke();
	}
}
