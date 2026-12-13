namespace FinanceManager.Domain.Contacts;

/// <summary>
/// Normalization mode applied to a raw search text before contact matching.
/// Mirrors the historically asymmetric pipeline behavior: recipient texts are umlaut-normalized,
/// payment subjects are not.
/// </summary>
public enum ContactMatchNormalizationMode
{
    /// <summary>
    /// Recipient mode: lowercase, trim end, then umlaut transcription (ä-&gt;ae, ß-&gt;ss).
    /// </summary>
    Recipient = 0,

    /// <summary>
    /// Payment subject mode: lowercase and trim end only, no umlaut transcription of the search text.
    /// </summary>
    PaymentSubject = 1
}
