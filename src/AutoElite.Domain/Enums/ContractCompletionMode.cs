namespace AutoElite.Domain.Enums;

/// <summary>When a contract is completed after successful training.</summary>
public enum ContractCompletionMode
{
    /// <summary>The contract is completed when the certificate of completed training is issued.</summary>
    OnCertificate = 1,

    /// <summary>A manager completes the contract by hand.</summary>
    Manual = 2
}
