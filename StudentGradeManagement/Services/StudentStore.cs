using System.Text.Json;
using StudentGradeManagement.Models;

namespace StudentGradeManagement.Services;

public sealed class StudentStore
{
	private readonly string _filePath = Path.Combine(FileSystem.AppDataDirectory, "students.json");
	private readonly SemaphoreSlim _gate = new(1, 1);
	private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

	public async Task<IReadOnlyList<Student>> GetAllAsync()
	{
		await _gate.WaitAsync();
		try
		{
			return await ReadAllAsync();
		}
		finally
		{
			_gate.Release();
		}
	}

	public async Task SaveAsync(Student student)
	{
		if (string.IsNullOrWhiteSpace(student.FullName)
			|| string.IsNullOrWhiteSpace(student.StudentNumber)
			|| string.IsNullOrWhiteSpace(student.Course))
		{
			throw new InvalidOperationException("Name, student number and course are required.");
		}

		await _gate.WaitAsync();
		try
		{
			var students = await ReadAllAsync();
			var duplicateNumber = students.Any(existing =>
				existing.Id != student.Id
				&& string.Equals(existing.StudentNumber.Trim(), student.StudentNumber.Trim(), StringComparison.OrdinalIgnoreCase));
			if (duplicateNumber)
			{
				throw new InvalidOperationException("That student number is already in use.");
			}

			var now = DateTimeOffset.UtcNow;
			var existingStudent = students.FirstOrDefault(existing => existing.Id == student.Id);
			student.StudentNumber = student.StudentNumber.Trim();
			student.FullName = student.FullName.Trim();
			student.Email = student.Email.Trim();
			student.Course = student.Course.Trim();
			student.UpdatedAtUtc = now;

			if (existingStudent is null)
			{
				student.Id = Guid.NewGuid();
				student.CreatedAtUtc = now;
				students.Add(student);
			}
			else
			{
				student.CreatedAtUtc = existingStudent.CreatedAtUtc;
				students[students.IndexOf(existingStudent)] = student;
			}

			await WriteAllAsync(students);
		}
		finally
		{
			_gate.Release();
		}
	}

	public async Task SetActiveAsync(Guid id, bool isActive)
	{
		await _gate.WaitAsync();
		try
		{
			var students = await ReadAllAsync();
			var student = students.FirstOrDefault(existing => existing.Id == id)
				?? throw new InvalidOperationException("The student could not be found.");
			student.IsActive = isActive;
			student.UpdatedAtUtc = DateTimeOffset.UtcNow;
			await WriteAllAsync(students);
		}
		finally
		{
			_gate.Release();
		}
	}

	public async Task DeleteAsync(Guid id)
	{
		await _gate.WaitAsync();
		try
		{
			var students = await ReadAllAsync();
			if (students.RemoveAll(student => student.Id == id) == 0)
			{
				throw new InvalidOperationException("The student could not be found.");
			}

			await WriteAllAsync(students);
		}
		finally
		{
			_gate.Release();
		}
	}

	private async Task<List<Student>> ReadAllAsync()
	{
		if (!File.Exists(_filePath))
		{
			var demoStudents = CreateDemoStudents();
			await WriteAllAsync(demoStudents);
			return demoStudents;
		}

		await using var stream = File.OpenRead(_filePath);
		return await JsonSerializer.DeserializeAsync<List<Student>>(stream, JsonOptions) ?? [];
	}

	private static List<Student> CreateDemoStudents()
	{
		string[] names =
		[
			"Aarav Shah", "Maya Patel", "Daniel Kim", "Leila Ahmed",
			"Ravi Perera", "Sofia Martinez", "Ethan Brooks", "Amara Okafor",
			"Oliver Chen", "Priya Nair", "Noah Wilson", "Zara Hussain"
		];
		string[] courses = ["BSc Computer Science", "BSc Data Science", "BEng Software Engineering"];
		var now = DateTimeOffset.UtcNow;

		return names.Select((name, index) => new Student
		{
			Id = Guid.NewGuid(),
			StudentNumber = $"STU-2026-{index + 1:000}",
			FullName = name,
			Email = $"student{index + 1:000}@example.edu",
			Course = courses[index % courses.Length],
			ClassCode = courses[index % courses.Length] switch
			{
				"BSc Computer Science" => index % 2 == 0 ? "CS-2A" : "CS-2B",
				"BSc Data Science" => "DS-1A",
				_ => "SE-1A"
			},
			YearOfStudy = index % 3 + 1,
			IsActive = index < 10,
			CreatedAtUtc = now.AddDays(-index * 3),
			UpdatedAtUtc = now.AddDays(-index * 3)
		}).ToList();
	}

	private async Task WriteAllAsync(List<Student> students)
	{
		var temporaryPath = _filePath + ".tmp";
		await using (var stream = File.Create(temporaryPath))
		{
			await JsonSerializer.SerializeAsync(stream, students, JsonOptions);
		}

		File.Move(temporaryPath, _filePath, overwrite: true);
	}
}
