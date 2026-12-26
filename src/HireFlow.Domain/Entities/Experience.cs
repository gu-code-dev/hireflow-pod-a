namespace HireFlow.Domain.Entities;

public sealed class Experience
{
    public Guid Id { get; private set; }
    public Guid ProfileId { get; private set; }
    public string CompanyName { get; private set; } = string.Empty;
    public string RoleTitle { get; private set; } = string.Empty;
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public string Description { get; private set; } = string.Empty;

    private Experience() { }

    private Experience(
        Guid id,
        Guid profileId,
        string companyName,
        string roleTitle,
        DateOnly startDate,
        DateOnly? endDate,
        string description)
    {
        Id = id;
        ProfileId = profileId;
        CompanyName = companyName;
        RoleTitle = roleTitle;
        StartDate = startDate;
        EndDate = endDate;
        Description = description;
    }

    public static Experience Create(
        Guid profileId,
        string companyName,
        string roleTitle,
        DateOnly startDate,
        DateOnly? endDate = null,
        string description = "")
    {
        if (profileId == Guid.Empty)
        {
            throw new ArgumentException("ProfileId is required.", nameof(profileId));
        }

        if (string.IsNullOrWhiteSpace(companyName))
        {
            throw new ArgumentException("Company name is required.", nameof(companyName));
        }

        if (string.IsNullOrWhiteSpace(roleTitle))
        {
            throw new ArgumentException("Role title is required.", nameof(roleTitle));
        }

        if (endDate.HasValue && endDate.Value < startDate)
        {
            throw new ArgumentOutOfRangeException(nameof(endDate), "End date cannot be before start date.");
        }

        return new Experience(
            Guid.NewGuid(),
            profileId,
            companyName.Trim(),
            roleTitle.Trim(),
            startDate,
            endDate,
            description.Trim());
    }
}