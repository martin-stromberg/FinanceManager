namespace FinanceManager.Tests.E2E;

/// <summary>
/// Creates temporary files consumed by CSP browser flows.
/// </summary>
public static class CspTestFileFactory
{
    /// <summary>
    /// Creates the temporary text file used by the attachment upload/download browser flow.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token supplied by the running test.</param>
    /// <returns>The full path of the created file.</returns>
    public static async Task<string> CreateAttachmentFileAsync(CancellationToken cancellationToken)
    {
        var fileName = $"csp-attachment-{Guid.NewGuid():N}.txt";
        var tempFile = Path.Combine(Path.GetTempPath(), fileName);
        await File.WriteAllTextAsync(tempFile, "csp attachment upload probe", cancellationToken);
        return tempFile;
    }

    /// <summary>
    /// Creates a temporary ING statement CSV matching the account IBAN used by the import browser flow.
    /// </summary>
    /// <param name="iban">IBAN of the previously seeded target account.</param>
    /// <param name="cancellationToken">Cancellation token supplied by the running test.</param>
    /// <returns>The full path of the created CSV file.</returns>
    public static async Task<string> CreateIngCsvFileAsync(string iban, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(iban);

        var csv = "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n" +
                  "\r\n" +
                  $"IBAN;{iban}\r\n" +
                  "Kontoname;Girokonto\r\n" +
                  "Bank;ING\r\n" +
                  "Kunde;Admin\r\n" +
                  "Zeitraum;02.11.2025 - 02.12.2025\r\n" +
                  "Saldo;2.776,45;EUR\r\n" +
                  "\r\n" +
                  "Sortierung;Datum absteigend\r\n" +
                  "\r\n" +
                  "\r\n" +
                  "Buchung;Valuta;Auftraggeber/Empfänger;Buchungstext;Verwendungszweck;Saldo;Währung;Betrag;Währung\r\n" +
                  "02.12.2025;02.12.2025;Testempfänger;Überweisung;Ihr Einkauf;2.776,45;EUR;-206,44;EUR\r\n";

        var tempFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}-csp-ing.csv");
        await File.WriteAllTextAsync(tempFile, csv, cancellationToken);
        return tempFile;
    }
}
