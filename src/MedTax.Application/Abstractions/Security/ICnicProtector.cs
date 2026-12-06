namespace MedTax.Application.Abstractions.Security;

/// <summary>CNIC encryption at the persistence boundary (same algorithm as other at-rest secrets).</summary>
public interface ICnicProtector : ISecretProtector;