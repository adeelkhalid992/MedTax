namespace Pakistan.Fiscal.Core.Validation;

public static class FieldLimits
{
    public const int NtnFbrCoreDigits = 7;
    public const int NtnWithCheckDigitMax = 8;
    public const int CnicDigits = 13;
    public const int PatientNameMax = 100;
    public const int TenantUsernameMin = 3;
    public const int TenantUsernameMax = 64;
    public const int CreditNoteReasonMax = 500;
    public const int OutletNameMin = 2;
    public const int OutletNameMax = 100;
    public const int FeeDecimalPlaces = 2;
    public const decimal MaxFee = 9_999_999.99m;
    public const decimal MinFeeForFbr = 500m;
    public const decimal MinConsultationPraPunjab = 1_500m;
    public const decimal MinBedPraPunjab = 6_000m;
    public const string CnicPattern = @"^\d{13}$";
    public const string NtnWithCheckDigitPattern = @"^(?:\d{7,8}|[A-Z]\d{6,7})$";
}