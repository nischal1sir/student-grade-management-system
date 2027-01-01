namespace StudentGradeManagement.Models;

public sealed class Student
{
	public Guid Id { get; set; }
	public string StudentNumber { get; set; } = string.Empty;
	public string FullName { get; set; } = string.Empty;
	public string Email { get; set; } = string.Empty;
	public string Course { get; set; } = string.Empty;
	public string ClassCode { get; set; } = string.Empty;
	public int YearOfStudy { get; set; } = 1;
	public bool IsActive { get; set; } = true;
	public string? ProfilePictureDataUrl { get; set; }
	public DateTimeOffset CreatedAtUtc { get; set; }
	public DateTimeOffset UpdatedAtUtc { get; set; }
}
