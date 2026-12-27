using HireFlow.Domain.Entities;

using Microsoft.EntityFrameworkCore;

namespace HireFlow.Infrastructure.Persistence;

public sealed class HireFlowDbContext(DbContextOptions<HireFlowDbContext> options) : DbContext(options)
{
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Profile> Profiles => Set<Profile>();
    public DbSet<SkillDefinition> Skills => Set<SkillDefinition>();
    public DbSet<ProfileSkill> ProfileSkills => Set<ProfileSkill>();
    public DbSet<Experience> Experiences => Set<Experience>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Opening> Openings => Set<Opening>();
    public DbSet<Application> Applications => Set<Application>();
    public DbSet<Feedback> Feedbacks => Set<Feedback>();
    public DbSet<WeeklyPlan> WeeklyPlans => Set<WeeklyPlan>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HireFlowDbContext).Assembly);
    }
}