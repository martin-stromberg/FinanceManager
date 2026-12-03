using System.IO.Compression;
using System.Text;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Shared builders for the camt.052 test fixtures: ZIP archives assembled in memory via
/// <see cref="ZipArchive"/> and inline XML documents modelled on the evidenced exports
/// (<c>2026.09.01.xml</c> ff. of <c>…-camt52v2Booked.ZIP</c>/<c>…-camt52v8Booked.ZIP</c>). The
/// builders expose every structural knob the tests need (namespace version, entry status,
/// account identification, optional blocks) so each test file can compose its own scenario
/// without duplicating the XML boilerplate.
/// </summary>
internal static class CamtTestData
{
    /// <summary>The evidenced account IBAN of the export fixtures.</summary>
    internal const string Iban = "DE60400501500454091869";

    /// <summary>The camt.052 version-2 namespace URI.</summary>
    internal const string V2Namespace = "urn:iso:std:iso:20022:tech:xsd:camt.052.001.02";

    /// <summary>The camt.052 version-8 namespace URI.</summary>
    internal const string V8Namespace = "urn:iso:std:iso:20022:tech:xsd:camt.052.001.08";

    /// <summary>Builds a ZIP archive in memory with the given entries.</summary>
    /// <param name="entries">The entries in archive order.</param>
    /// <returns>The complete archive bytes.</returns>
    internal static byte[] CreateZip(params ZipEntrySpec[] entries)
    {
        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var spec in entries)
            {
                var entry = zip.CreateEntry(spec.Name);
                using var stream = entry.Open();
                var bytes = spec.Content as byte[] ?? Encoding.UTF8.GetBytes((string)spec.Content);
                stream.Write(bytes, 0, bytes.Length);
            }
        }

        return memory.ToArray();
    }

    /// <summary>
    /// Patches the declared uncompressed size of the first central-directory entry of a ZIP archive.
    /// The decompressed content stays untouched, so the archive reports a metadata size that does
    /// not match the actually extracted bytes - the fixture for the declared-vs-actual mismatch
    /// rejection.
    /// </summary>
    /// <param name="name">The entry name.</param>
    /// <param name="content">The entry content.</param>
    /// <param name="declaredSize">The fake uncompressed size to write into the central directory.</param>
    /// <returns>The patched archive bytes.</returns>
    internal static byte[] CreateZipWithPatchedUncompressedSize(string name, string content, int declaredSize)
    {
        var bytes = CreateZip(new ZipEntrySpec(name, content));
        for (var i = 0; i + 28 <= bytes.Length; i++)
        {
            // Central directory file header signature "PK\x01\x02"; the uncompressed size is a
            // little-endian UInt32 at offset 24.
            if (bytes[i] == 0x50 && bytes[i + 1] == 0x4B && bytes[i + 2] == 0x01 && bytes[i + 3] == 0x02)
            {
                var patch = BitConverter.GetBytes(declaredSize);
                Array.Copy(patch, 0, bytes, i + 24, 4);
                break;
            }
        }

        return bytes;
    }

    /// <summary>
    /// Creates content with a bounded compression ratio: <paramref name="randomSize"/> leading
    /// pseudo-random bytes (incompressible) followed by a repeating run that deflates to almost
    /// nothing. Used to craft archive fixtures that exceed the uncompressed size limits without
    /// tripping the compression-ratio or compressed-size checks.
    /// </summary>
    /// <param name="totalSize">The total uncompressed size in bytes.</param>
    /// <param name="randomSize">The number of leading incompressible bytes.</param>
    /// <returns>The content bytes.</returns>
    internal static byte[] ModeratelyCompressibleContent(int totalSize, int randomSize)
    {
        var bytes = new byte[totalSize];
        new Random(42).NextBytes(bytes.AsSpan(0, randomSize));
        for (var i = randomSize; i < bytes.Length; i++)
        {
            bytes[i] = (byte)'A';
        }

        return bytes;
    }

    /// <summary>
    /// Wraps the given <c>Rpt</c> fragments into a complete camt <c>Document</c> with a
    /// <c>BkToCstmrAcctRpt</c> root structure.
    /// </summary>
    /// <param name="ns">The camt namespace URI.</param>
    /// <param name="reports">The raw <c>Rpt</c> element strings.</param>
    /// <returns>The XML document string.</returns>
    internal static string Document(string ns, params string[] reports)
        => "<?xml version=\"1.0\" encoding=\"UTF-8\"?>"
           + $"<Document xmlns=\"{ns}\" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\""
           + $" xsi:schemaLocation=\"{ns} {ns[(ns.LastIndexOf(':') + 1)..]}.xsd\">"
           + "<BkToCstmrAcctRpt><GrpHdr><MsgId>camt52_TEST</MsgId><CreDtTm>2026-11-21T11:55:07+01:00</CreDtTm></GrpHdr>"
           + string.Concat(reports)
           + "</BkToCstmrAcctRpt></Document>";

    /// <summary>Wraps the given reports into a version-2 camt document.</summary>
    /// <param name="reports">The raw <c>Rpt</c> element strings.</param>
    /// <returns>The XML document string.</returns>
    internal static string V2Document(params string[] reports) => Document(V2Namespace, reports);

    /// <summary>Wraps the given reports into a version-8 camt document.</summary>
    /// <param name="reports">The raw <c>Rpt</c> element strings.</param>
    /// <returns>The XML document string.</returns>
    internal static string V8Document(params string[] reports) => Document(V8Namespace, reports);

    /// <summary>
    /// Builds a <c>Rpt</c> element from its three content parts.
    /// </summary>
    /// <param name="accountXml">The <c>Acct</c> element; defaults to <see cref="IbanAccount"/>.</param>
    /// <param name="balances">Concatenated <c>Bal</c> elements; may be empty.</param>
    /// <param name="ntries">Concatenated <c>Ntry</c> elements; may be empty.</param>
    /// <returns>The <c>Rpt</c> element string.</returns>
    internal static string Report(string? accountXml = null, string balances = "", string ntries = "")
        => "<Rpt><Id>camt052_TEST</Id><CreDtTm>2026-11-21T11:55:07+01:00</CreDtTm>"
           + (accountXml ?? IbanAccount()) + balances + ntries + "</Rpt>";

    /// <summary>
    /// The evidenced account block: <c>Acct/Id/IBAN</c>, <c>Ccy</c> and the servicer element.
    /// </summary>
    /// <param name="iban">The account IBAN; defaults to <see cref="Iban"/>.</param>
    /// <returns>The <c>Acct</c> element string.</returns>
    internal static string IbanAccount(string iban = Iban)
        => $"<Acct><Id><IBAN>{iban}</IBAN></Id><Ccy>EUR</Ccy>"
           + "<Svcr><FinInstnId><BIC>WELADED1MST</BIC><Nm>SPARKASSE MUENSTERLAND OST</Nm>"
           + "<Othr><Id>DE126118025</Id><Issr>UmsStId</Issr></Othr></FinInstnId></Svcr></Acct>";

    /// <summary>
    /// An account block without IBAN: <c>Acct/Id/Othr/Id</c> as the grouping fallback.
    /// </summary>
    /// <param name="otherId">The proprietary account identification.</param>
    /// <returns>The <c>Acct</c> element string.</returns>
    internal static string OtherAccount(string otherId)
        => $"<Acct><Id><Othr><Id>{otherId}</Id></Othr></Id><Ccy>EUR</Ccy></Acct>";

    /// <summary>
    /// Builds the two <c>Bal</c> elements (opening/closing balance) of a report.
    /// </summary>
    /// <param name="openCode">The opening balance code (<c>PRCD</c> for v2, <c>OPBD</c> for v8).</param>
    /// <param name="openDate">The opening balance date (ISO).</param>
    /// <param name="closeCode">The closing balance code (<c>CLBD</c>).</param>
    /// <param name="closeDate">The closing balance date (ISO).</param>
    /// <returns>The concatenated <c>Bal</c> element strings.</returns>
    internal static string Balances(string openCode, string openDate, string closeCode, string closeDate)
        => Balance(openCode, "30653.36", openDate) + Balance(closeCode, "30792.36", closeDate);

    private static string Balance(string code, string amount, string date)
        => $"<Bal><Tp><CdOrPrtry><Cd>{code}</Cd></CdOrPrtry></Tp><Amt Ccy=\"EUR\">{amount}</Amt>"
           + $"<CdtDbtInd>CRDT</CdtDbtInd><Dt><Dt>{date}</Dt></Dt></Bal>";

    /// <summary>
    /// Builds a single <c>Ntry</c> element covering both evidenced version shapes: the v2 text form
    /// of <c>Sts</c>/<c>BIC</c>/<c>Dbtr/Nm</c> vs. the v8 wrapped form
    /// <c>Sts/Cd</c>, <c>BICFI</c>, <c>Dbtr/Pty/Nm</c>, <c>BkTxCd/Domn</c> and the repeated
    /// <c>TxDtls/Amt</c>. Optional blocks (<c>Refs</c>, <c>RltdPties</c>, <c>AddtlNtryInf</c>,
    /// <c>NtryDtls</c>) can be dropped individually; mandatory fields can be blanked to exercise the
    /// rejection rules.
    /// </summary>
    /// <param name="v8"><see langword="true"/> renders the version-8 shapes.</param>
    /// <param name="amount">The <c>Amt</c> text; <see langword="null"/> drops the element.</param>
    /// <param name="ccy">The <c>Amt/@Ccy</c> attribute; <see langword="null"/> drops the attribute.</param>
    /// <param name="cdtDbt">The <c>CdtDbtInd</c> text; <see langword="null"/> drops the element.</param>
    /// <param name="status">The entry status token (<c>BOOK</c>, <c>PDNG</c>, …).</param>
    /// <param name="bookingDate">The <c>BookgDt/Dt</c> text; <see langword="null"/> drops
    /// <c>BookgDt</c>, other values are inserted verbatim (e.g. unparseable dates).</param>
    /// <param name="valDt">The <c>ValDt/Dt</c> text; <see langword="null"/> drops <c>ValDt</c>.</param>
    /// <param name="acctSvcrRef">The <c>AcctSvcrRef</c> text; <see langword="null"/> drops the
    /// element.</param>
    /// <param name="fiUmsatzRef">The <c>Refs/Prtry[Tp=FI-UMSATZ-ID]/Ref</c> text;
    /// <see langword="null"/> drops the whole <c>Refs</c> block.</param>
    /// <param name="includeTxDtls"><see langword="false"/> drops the whole <c>NtryDtls</c> block.</param>
    /// <param name="includeDbtr"><see langword="false"/> drops the debtor side of
    /// <c>RltdPties</c>.</param>
    /// <param name="includeCdtr"><see langword="false"/> drops the creditor side of
    /// <c>RltdPties</c>.</param>
    /// <param name="addtl">The <c>AddtlNtryInf</c> text; <see langword="null"/> drops the
    /// element.</param>
    /// <returns>The <c>Ntry</c> element string.</returns>
    internal static string Ntry(
        bool v8 = false,
        string? amount = "139.00",
        string? ccy = "EUR",
        string? cdtDbt = "CRDT",
        string status = "BOOK",
        string? bookingDate = "2026-09-01",
        string? valDt = "2026-09-02",
        string? acctSvcrRef = "NONREF",
        string? fiUmsatzRef = "2026-09-01-00.04.15.622214",
        bool includeTxDtls = true,
        bool includeDbtr = true,
        bool includeCdtr = true,
        string? addtl = "SONST.GUTSCHRIFT")
    {
        var builder = new StringBuilder("<Ntry>");
        if (amount is not null)
        {
            builder.Append(ccy is null ? $"<Amt>{amount}</Amt>" : $"<Amt Ccy=\"{ccy}\">{amount}</Amt>");
        }

        if (cdtDbt is not null)
        {
            builder.Append($"<CdtDbtInd>{cdtDbt}</CdtDbtInd>");
        }

        builder.Append(v8 ? $"<Sts><Cd>{status}</Cd></Sts>" : $"<Sts>{status}</Sts>");
        if (bookingDate is not null)
        {
            builder.Append($"<BookgDt><Dt>{bookingDate}</Dt></BookgDt>");
        }

        if (valDt is not null)
        {
            builder.Append($"<ValDt><Dt>{valDt}</Dt></ValDt>");
        }

        if (acctSvcrRef is not null)
        {
            builder.Append($"<AcctSvcrRef>{acctSvcrRef}</AcctSvcrRef>");
        }

        builder.Append("<BkTxCd/>");
        if (includeTxDtls)
        {
            builder.Append("<NtryDtls><TxDtls>");
            if (fiUmsatzRef is not null)
            {
                builder.Append($"<Refs><Prtry><Tp>FI-UMSATZ-ID</Tp><Ref>{fiUmsatzRef}</Ref></Prtry></Refs>");
            }

            if (v8)
            {
                builder.Append("<Amt Ccy=\"EUR\">139.00</Amt>");
                builder.Append("<BkTxCd><Domn><Cd>PMNT</Cd><Fmly><Cd>RCDT</Cd><SubFmlyCd>ESCT</SubFmlyCd></Fmly></Domn>"
                               + "<Prtry><Cd>NTRF+166+7035+000</Cd><Issr>DK</Issr></Prtry></BkTxCd>");
            }
            else
            {
                builder.Append("<BkTxCd><Prtry><Cd>NTRF+166+7035+000</Cd><Issr>DK</Issr></Prtry></BkTxCd>");
            }

            if (includeDbtr || includeCdtr)
            {
                builder.Append("<RltdPties>");
                if (includeDbtr)
                {
                    builder.Append(v8
                        ? "<Dbtr><Pty><Nm>Stromberg, Martin</Nm></Pty></Dbtr>"
                        : "<Dbtr><Nm>Stromberg, Martin</Nm></Dbtr>");
                    builder.Append("<DbtrAcct><Id><IBAN>DE38500105175423366608</IBAN></Id></DbtrAcct>");
                }

                if (includeCdtr)
                {
                    builder.Append(v8
                        ? "<Cdtr><Pty><Nm>Martin Stromberg</Nm><Id><PrvtId><Othr><Id>DE47ZZZ00000078566</Id></Othr></PrvtId></Id></Pty></Cdtr>"
                        : "<Cdtr><Nm>Martin Stromberg</Nm><Id><PrvtId><Othr><Id>DE47ZZZ00000078566</Id></Othr></PrvtId></Id></Cdtr>");
                    builder.Append($"<CdtrAcct><Id><IBAN>{Iban}</IBAN></Id></CdtrAcct>");
                }

                builder.Append("</RltdPties>");
                builder.Append(v8
                    ? "<RltdAgts><DbtrAgt><FinInstnId><BICFI>INGDDEFFXXX</BICFI></FinInstnId></DbtrAgt>"
                      + "<CdtrAgt><FinInstnId><BICFI>WELADED1MST</BICFI></FinInstnId></CdtrAgt></RltdAgts>"
                    : "<RltdAgts><DbtrAgt><FinInstnId><BIC>INGDDEFFXXX</BIC></FinInstnId></DbtrAgt>"
                      + "<CdtrAgt><FinInstnId><BIC>WELADED1MST</BIC></FinInstnId></CdtrAgt></RltdAgts>");
            }

            builder.Append("</TxDtls></NtryDtls>");
        }

        if (addtl is not null)
        {
            builder.Append($"<AddtlNtryInf>{addtl}</AddtlNtryInf>");
        }

        builder.Append("</Ntry>");
        return builder.ToString();
    }

    /// <summary>
    /// The evidenced three-day archive: entries <c>2026.09.01.xml</c>, <c>2026.10.01.xml</c>,
    /// <c>2026.11.02.xml</c>, each a single-report document for <see cref="Iban"/> with one booked
    /// 139,00 EUR credit whose subject is the evidenced <c>FI-UMSATZ-ID</c> reference.
    /// </summary>
    /// <param name="v8"><see langword="true"/> builds the version-8 archive.</param>
    /// <returns>The archive bytes.</returns>
    internal static byte[] EvidenceArchive(bool v8)
    {
        var days = new (string Name, string Booking, string Valuta, string Ref)[]
        {
            ("2026.09.01.xml", "2026-09-01", "2026-09-02", "2026-09-01-00.04.15.622214"),
            ("2026.10.01.xml", "2026-10-01", "2026-10-02", "2026-10-01-00.09.15.794691"),
            ("2026.11.02.xml", "2026-11-02", "2026-11-03", "2026-10-31-00.10.30.923086")
        };
        var entries = days
            .Select(day =>
            {
                var ntry = Ntry(
                    v8: v8,
                    bookingDate: day.Booking,
                    valDt: day.Valuta,
                    acctSvcrRef: v8 ? day.Ref : "NONREF",
                    fiUmsatzRef: day.Ref,
                    addtl: v8 ? "SONSTIGE GUTSCHRIFT" : "SONST.GUTSCHRIFT");
                var previousDay = DateOnly.Parse(day.Booking).AddDays(-1).ToString("yyyy-MM-dd");
                var balances = Balances(v8 ? "OPBD" : "PRCD", previousDay, "CLBD", day.Booking);
                var doc = Document(v8 ? V8Namespace : V2Namespace, Report(balances: balances, ntries: ntry));
                return new ZipEntrySpec(day.Name, doc);
            })
            .ToArray();
        return CreateZip(entries);
    }
}

/// <summary>
/// One archive entry specification for <see cref="CamtTestData.CreateZip"/>; call sites use the
/// target-typed shorthand <c>new("entry.xml", xml)</c>.
/// </summary>
/// <param name="Name">The flat entry name inside the archive.</param>
/// <param name="Content">The entry content - a <see cref="string"/> (UTF-8 encoded) or a
/// <see cref="byte"/> array.</param>
/// <returns>The result.</returns>
internal sealed record ZipEntrySpec(string Name, object Content);
