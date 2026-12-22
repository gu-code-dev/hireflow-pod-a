using HireFlow.Domain.Enums;
using HireFlow.Domain.Exceptions;

namespace HireFlow.Domain.Services;

public static class ApplicationStatusMachine
{
    public static ApplicationStatus Transition(ApplicationStatus current, ApplicationStatus next) =>
        (current, next) switch
        {
            (ApplicationStatus.Saved, ApplicationStatus.Applied) => ApplicationStatus.Applied,
            (ApplicationStatus.Saved, ApplicationStatus.Withdrawn) => ApplicationStatus.Withdrawn,

            (ApplicationStatus.Applied, ApplicationStatus.Screening) => ApplicationStatus.Screening,
            (ApplicationStatus.Applied, ApplicationStatus.Rejected) => ApplicationStatus.Rejected,
            (ApplicationStatus.Applied, ApplicationStatus.Withdrawn) => ApplicationStatus.Withdrawn,

            (ApplicationStatus.Screening, ApplicationStatus.Interview) => ApplicationStatus.Interview,
            (ApplicationStatus.Screening, ApplicationStatus.Rejected) => ApplicationStatus.Rejected,
            (ApplicationStatus.Screening, ApplicationStatus.Withdrawn) => ApplicationStatus.Withdrawn,

            (ApplicationStatus.Interview, ApplicationStatus.Offer) => ApplicationStatus.Offer,
            (ApplicationStatus.Interview, ApplicationStatus.Rejected) => ApplicationStatus.Rejected,
            (ApplicationStatus.Interview, ApplicationStatus.Withdrawn) => ApplicationStatus.Withdrawn,

            (ApplicationStatus.Offer, ApplicationStatus.Withdrawn) => ApplicationStatus.Withdrawn,

            _ => throw new InvalidStatusTransitionException(current, next)
        };

    public static bool CanTransition(ApplicationStatus current, ApplicationStatus next) =>
        (current, next) switch
        {
            (ApplicationStatus.Saved, ApplicationStatus.Applied or ApplicationStatus.Withdrawn) => true,
            (ApplicationStatus.Applied, ApplicationStatus.Screening or ApplicationStatus.Rejected or ApplicationStatus.Withdrawn) => true,
            (ApplicationStatus.Screening, ApplicationStatus.Interview or ApplicationStatus.Rejected or ApplicationStatus.Withdrawn) => true,
            (ApplicationStatus.Interview, ApplicationStatus.Offer or ApplicationStatus.Rejected or ApplicationStatus.Withdrawn) => true,
            (ApplicationStatus.Offer, ApplicationStatus.Withdrawn) => true,
            _ => false
        };
}