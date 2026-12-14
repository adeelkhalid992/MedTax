using FluentValidation;
using MedTax.Application.Billing;
using MedTax.Application.Abstractions.Reference;
using MedTax.Application.Patients;
using Pakistan.Fiscal.Core.Validation;

namespace MedTax.Application.Validation;

public sealed class RegisterPatientCommandValidator : AbstractValidator<RegisterPatientCommand>
{
    public RegisterPatientCommandValidator(IGeoReferenceService geo)
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(FieldLimits.PatientNameMax);
        RuleFor(x => x.Province)
            .NotEmpty()
            .MaximumLength(50)
            .Must(p => geo.TryGetCanonicalProvince(p, out _))
            .WithMessage("Province must be a valid Pakistan province or territory.");
        RuleFor(x => x.District).NotEmpty().MaximumLength(100);
        RuleFor(x => x)
            .Must(c => geo.IsValidPair(c.Province, c.District))
            .WithMessage("District must belong to the selected province.");
        RuleFor(x => x.Cnic)
            .Must(c => string.IsNullOrWhiteSpace(c) || FieldNormalizer.IsValidCnic(c))
            .WithMessage("CNIC must be exactly 13 digits.");
    }
}

public sealed class CreateBillingCommandValidator : AbstractValidator<CreateBillingCommand>
{
    public CreateBillingCommandValidator()
    {
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.OutletId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Description).NotEmpty().MaximumLength(200);
            line.RuleFor(l => l.Rate).GreaterThanOrEqualTo(0).LessThanOrEqualTo(FieldLimits.MaxFee);
            line.RuleFor(l => l.Quantity).GreaterThan(0);
        });
    }
}

public sealed class SaveBillingDraftCommandValidator : AbstractValidator<SaveBillingDraftCommand>
{
    public SaveBillingDraftCommandValidator()
    {
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.OutletId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Description).NotEmpty().MaximumLength(200);
            line.RuleFor(l => l.Rate).GreaterThanOrEqualTo(0).LessThanOrEqualTo(FieldLimits.MaxFee);
            line.RuleFor(l => l.Quantity).GreaterThan(0);
        });
    }
}

public sealed class UpdateBillingDraftCommandValidator : AbstractValidator<UpdateBillingDraftCommand>
{
    public UpdateBillingDraftCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.OutletId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleFor(x => x.RowVersion).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Description).NotEmpty().MaximumLength(200);
            line.RuleFor(l => l.Rate).GreaterThanOrEqualTo(0).LessThanOrEqualTo(FieldLimits.MaxFee);
            line.RuleFor(l => l.Quantity).GreaterThan(0);
        });
    }
}

public sealed class FinalizeBillingCommandValidator : AbstractValidator<FinalizeBillingCommand>
{
    public FinalizeBillingCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}