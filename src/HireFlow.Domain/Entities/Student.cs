namespace HireFlow.Domain.Entities;

public sealed class Student
{
    public Guid Id { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public Profile? Profile { get; private set; }

    private Student() { }

    private Student(Guid id, string fullName, string email, DateTimeOffset createdAtUtc)
    {
        Id = id;
        FullName = fullName;
        Email = email;
        CreatedAtUtc = createdAtUtc;
    }

    public static Student Create(string fullName, string email, DateTimeOffset? createdAtUtc = null)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new ArgumentException("Student full name is required.", nameof(fullName));
        }

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@', StringComparison.Ordinal))
        {
            throw new ArgumentException("A valid student email is required.", nameof(email));
        }

        return new Student(Guid.NewGuid(), fullName.Trim(), email.Trim().ToLowerInvariant(), createdAtUtc ?? DateTimeOffset.UtcNow);
    }

    public void AttachProfile(Profile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (profile.StudentId != Id)
        {
            throw new InvalidOperationException("Profile does not belong to this student.");
        }

        Profile = profile;
    }

    public void UpdateName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new ArgumentException("Student full name is required.", nameof(fullName));
        }

        FullName = fullName.Trim();
    }
}