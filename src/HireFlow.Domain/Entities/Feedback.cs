namespace HireFlow.Domain.Entities;

public sealed class Feedback
{
    public Guid Id { get; private set; }
    public Guid ApplicationId { get; private set; }
    public int Rating { get; private set; }
    public string Comment { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private Feedback() { }

    private Feedback(Guid id, Guid applicationId, int rating, string comment, DateTimeOffset createdAtUtc)
    {
        Id = id;
        ApplicationId = applicationId;
        Rating = rating;
        Comment = comment;
        CreatedAtUtc = createdAtUtc;
    }

    public static Feedback Create(Guid applicationId, int rating, string comment, DateTimeOffset? createdAtUtc = null)
    {
        if (applicationId == Guid.Empty)
        {
            throw new ArgumentException("ApplicationId is required.", nameof(applicationId));
        }

        if (rating is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(rating), "Rating must be between 1 and 5.");
        }

        if (string.IsNullOrWhiteSpace(comment))
        {
            throw new ArgumentException("Feedback comment is required.", nameof(comment));
        }

        return new Feedback(Guid.NewGuid(), applicationId, rating, comment.Trim(), createdAtUtc ?? DateTimeOffset.UtcNow);
    }
}