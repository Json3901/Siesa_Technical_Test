using FluentValidation;

namespace Siesa.Business.Application.Common;

/// <summary>Mandatory reason of cancellations and inventory adjustments (HU-05, HU-07, HU-09).</summary>
public static class ReasonRules
{
    public const int ReasonMaxLength = 500;

    /// <summary>The reason is mandatory and fits the column (audit trail of why stock changed).</summary>
    public static IRuleBuilderOptions<T, string> ValidReason<T>(this IRuleBuilderInitial<T, string> rule)
        => rule
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Reason is required.")
            .MaximumLength(ReasonMaxLength).WithMessage($"Reason must be at most {ReasonMaxLength} characters.");
}
