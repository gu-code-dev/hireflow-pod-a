using HireFlow.Domain.Enums;

namespace HireFlow.Domain.Exceptions;

public sealed class InvalidStatusTransitionException : Exception
{
    public ApplicationStatus From { get; }
    public ApplicationStatus To { get; }

    public InvalidStatusTransitionException(ApplicationStatus from, ApplicationStatus to)
        : base($"Cannot transition application status from '{from}' to '{to}'.")
    {
        From = from;
        To = to;
    }
}