using FluentValidation;
using Siesa.Business.Domain.Catalog;

namespace Siesa.Business.Application.Modules.Catalog.Partners;

/// <summary>Supplier or customer as exposed by the API.</summary>
public sealed record PartnerDto(
    long Id,
    string Name,
    string? TaxId,
    string? Email,
    string? Phone,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>Read-side projections of suppliers or customers.</summary>
public interface IPartnerReadService<TPartner> where TPartner : BusinessPartner
{
    Task<PartnerDto?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PartnerDto>> SearchAsync(string? search, bool? isActive, CancellationToken cancellationToken = default);
}

/// <summary>Editable fields shared by the create and update commands.</summary>
public interface IPartnerInput
{
    string Name { get; }

    string? TaxId { get; }

    string? Email { get; }

    string? Phone { get; }
}

public interface IPartnerUpdate : IPartnerInput
{
    long Id { get; }
}

public static class PartnerRules
{
    public const int NameMaxLength = 200;
    public const int TaxIdMaxLength = 30;
    public const int EmailMaxLength = 150;
    public const int PhoneMaxLength = 30;

    /// <summary>Optional text: trimmed, and stored as null when blank.</summary>
    public static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static void Apply(BusinessPartner partner, IPartnerInput input, DateTimeOffset now)
    {
        partner.Name = input.Name.Trim();
        partner.TaxId = Optional(input.TaxId);
        partner.Email = Optional(input.Email);
        partner.Phone = Optional(input.Phone);
        partner.UpdatedAt = now;
    }
}

/// <summary>Validation shared by every supplier and customer command (HU-02.2).</summary>
public abstract class PartnerInputValidator<TCommand> : AbstractValidator<TCommand> where TCommand : IPartnerInput
{
    protected PartnerInputValidator()
    {
        RuleFor(command => command.Name).Cascade(CascadeMode.Stop).NotEmpty().WithMessage("Name is required.")
            .MaximumLength(PartnerRules.NameMaxLength);
        RuleFor(command => command.TaxId).MaximumLength(PartnerRules.TaxIdMaxLength);
        RuleFor(command => command.Email).MaximumLength(PartnerRules.EmailMaxLength)
            .EmailAddress().When(command => !string.IsNullOrWhiteSpace(command.Email)).WithMessage("Email is not valid.");
        RuleFor(command => command.Phone).MaximumLength(PartnerRules.PhoneMaxLength);
    }
}
