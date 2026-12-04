using FluentValidation;

namespace Siesa.Business.Application.Common;

/// <summary>Rules shared by every document cancellation (HU-07, HU-09).</summary>
public static class CancellationRules
{
    public const int ReasonMaxLength = 500;

    /// <summary>The reason is mandatory and fits the column (RN-07: cancelled documents keep why).</summary>
    public static IRuleBuilderOptions<T, string> ValidCancellationReason<T>(this IRuleBuilderInitial<T, string> rule)
        => rule
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Reason is required.")
            .MaximumLength(ReasonMaxLength).WithMessage($"Reason must be at most {ReasonMaxLength} characters.");
}
