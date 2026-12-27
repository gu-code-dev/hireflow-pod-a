namespace HireFlow.Domain.Entities;

public sealed class Company
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Industry { get; private set; } = string.Empty;
    public string? WebsiteUrl { get; private set; }

    private Company() { }

    private Company(Guid id, string name, string industry, string? websiteUrl)
    {
        Id = id;
        Name = name;
        Industry = industry;
        WebsiteUrl = websiteUrl;
    }

    public static Company Create(string name, string industry, string? websiteUrl = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Company name is required.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(industry))
        {
            throw new ArgumentException("Industry is required.", nameof(industry));
        }

        return new Company(Guid.NewGuid(), name.Trim(), industry.Trim(), websiteUrl?.Trim());
    }
}