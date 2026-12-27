namespace HireFlow.Domain.Entities;

public sealed class WeeklyPlan
{
    private readonly List<string> _goals = [];

    public Guid Id { get; private set; }
    public Guid StudentId { get; private set; }
    public DateOnly WeekStartDate { get; private set; }
    public int TargetApplications { get; private set; }
    public int CompletedApplications { get; private set; }
    public IReadOnlyCollection<string> Goals => _goals.AsReadOnly();

    private WeeklyPlan() { }

    private WeeklyPlan(Guid id, Guid studentId, DateOnly weekStartDate, int targetApplications)
    {
        Id = id;
        StudentId = studentId;
        WeekStartDate = weekStartDate;
        TargetApplications = targetApplications;
        CompletedApplications = 0;
    }

    public static WeeklyPlan Create(Guid studentId, DateOnly weekStartDate, int targetApplications)
    {
        if (studentId == Guid.Empty)
        {
            throw new ArgumentException("StudentId is required.", nameof(studentId));
        }

        if (targetApplications <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(targetApplications), "Target applications must be greater than zero.");
        }

        return new WeeklyPlan(Guid.NewGuid(), studentId, weekStartDate, targetApplications);
    }

    public void AddGoal(string goal)
    {
        if (string.IsNullOrWhiteSpace(goal))
        {
            throw new ArgumentException("Goal text cannot be empty.", nameof(goal));
        }

        _goals.Add(goal.Trim());
    }

    public void RecordApplicationSubmitted() => CompletedApplications++;
}