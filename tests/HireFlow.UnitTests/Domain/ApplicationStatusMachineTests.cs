using HireFlow.Domain.Entities;
using HireFlow.Domain.Enums;
using HireFlow.Domain.Events;
using HireFlow.Domain.Exceptions;
using HireFlow.Domain.Services;

namespace HireFlow.UnitTests.Domain;

public sealed class ApplicationStatusMachineTests
{
    [Theory]
    [InlineData(ApplicationStatus.Saved, ApplicationStatus.Applied)]
    [InlineData(ApplicationStatus.Saved, ApplicationStatus.Withdrawn)]
    [InlineData(ApplicationStatus.Applied, ApplicationStatus.Screening)]
    [InlineData(ApplicationStatus.Applied, ApplicationStatus.Rejected)]
    [InlineData(ApplicationStatus.Applied, ApplicationStatus.Withdrawn)]
    [InlineData(ApplicationStatus.Screening, ApplicationStatus.Interview)]
    [InlineData(ApplicationStatus.Screening, ApplicationStatus.Rejected)]
    [InlineData(ApplicationStatus.Screening, ApplicationStatus.Withdrawn)]
    [InlineData(ApplicationStatus.Interview, ApplicationStatus.Offer)]
    [InlineData(ApplicationStatus.Interview, ApplicationStatus.Rejected)]
    [InlineData(ApplicationStatus.Interview, ApplicationStatus.Withdrawn)]
    [InlineData(ApplicationStatus.Offer, ApplicationStatus.Withdrawn)]
    public void Transition_WhenMoveIsValid_ReturnsNextStatus(ApplicationStatus from, ApplicationStatus to)
    {
        var result = ApplicationStatusMachine.Transition(from, to);

        Assert.Equal(to, result);
        Assert.True(ApplicationStatusMachine.CanTransition(from, to));
    }

    [Theory]
    [InlineData(ApplicationStatus.Saved, ApplicationStatus.Screening)]
    [InlineData(ApplicationStatus.Saved, ApplicationStatus.Interview)]
    [InlineData(ApplicationStatus.Saved, ApplicationStatus.Offer)]
    [InlineData(ApplicationStatus.Saved, ApplicationStatus.Rejected)]
    [InlineData(ApplicationStatus.Applied, ApplicationStatus.Offer)]
    [InlineData(ApplicationStatus.Applied, ApplicationStatus.Interview)]
    [InlineData(ApplicationStatus.Applied, ApplicationStatus.Saved)]
    [InlineData(ApplicationStatus.Screening, ApplicationStatus.Offer)]
    [InlineData(ApplicationStatus.Screening, ApplicationStatus.Applied)]
    [InlineData(ApplicationStatus.Interview, ApplicationStatus.Screening)]
    [InlineData(ApplicationStatus.Offer, ApplicationStatus.Rejected)]
    [InlineData(ApplicationStatus.Rejected, ApplicationStatus.Applied)]
    [InlineData(ApplicationStatus.Withdrawn, ApplicationStatus.Applied)]
    public void Transition_WhenMoveIsInvalid_ThrowsInvalidStatusTransitionException(ApplicationStatus from, ApplicationStatus to)
    {
        var ex = Assert.Throws<InvalidStatusTransitionException>(() => ApplicationStatusMachine.Transition(from, to));

        Assert.Equal(from, ex.From);
        Assert.Equal(to, ex.To);
        Assert.False(ApplicationStatusMachine.CanTransition(from, to));
    }

    [Fact]
    public void Application_Save_StartsInSavedStatus()
    {
        var application = Application.Save(Guid.NewGuid(), Guid.NewGuid());

        Assert.Equal(ApplicationStatus.Saved, application.Status);
        Assert.Empty(application.DomainEvents);
    }

    [Fact]
    public void Application_MoveTo_WhenValid_UpdatesStatusAndRaisesApplicationMovedEvent()
    {
        var application = Application.Save(Guid.NewGuid(), Guid.NewGuid());

        application.MoveTo(ApplicationStatus.Applied);

        Assert.Equal(ApplicationStatus.Applied, application.Status);
        var domainEvent = Assert.Single(application.DomainEvents);
        var moved = Assert.IsType<ApplicationMoved>(domainEvent);
        Assert.Equal(application.Id, moved.ApplicationId);
        Assert.Equal(ApplicationStatus.Saved, moved.From);
        Assert.Equal(ApplicationStatus.Applied, moved.To);
    }

    [Fact]
    public void Application_MoveTo_WhenInvalid_ThrowsAndLeavesStateUnchanged()
    {
        var application = Application.Save(Guid.NewGuid(), Guid.NewGuid());
        application.MoveTo(ApplicationStatus.Applied);
        application.ClearDomainEvents();

        Assert.Throws<InvalidStatusTransitionException>(() => application.MoveTo(ApplicationStatus.Offer));

        Assert.Equal(ApplicationStatus.Applied, application.Status);
        Assert.Empty(application.DomainEvents);
    }
}