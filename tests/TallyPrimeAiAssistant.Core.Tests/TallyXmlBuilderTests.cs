using Microsoft.VisualStudio.TestTools.UnitTesting;
using TallyPrimeAiAssistant.Core.Models;
using TallyPrimeAiAssistant.Core.Tally;

namespace TallyPrimeAiAssistant.Core.Tests;

[TestClass]
public sealed class TallyXmlBuilderTests
{
    [TestMethod]
    public void BuildVoucherImportRequest_UsesTallyDebitCreditSigns()
    {
        var voucher = new VoucherDraft
        {
            VoucherType = "Sales",
            PartyLedgerName = "ABC Traders",
            Narration = "Test voucher"
        };
        voucher.LedgerLines.Add(new VoucherLedgerLine { LedgerName = "ABC Traders", Amount = 1000, IsDebit = true });
        voucher.LedgerLines.Add(new VoucherLedgerLine { LedgerName = "Sales Accounts", Amount = 1000, IsDebit = false });

        var xml = TallyXmlBuilder.BuildVoucherImportRequest(voucher, "Demo Company");

        Assert.IsTrue(xml.Contains("<REPORTNAME>Vouchers</REPORTNAME>", StringComparison.Ordinal));
        Assert.IsTrue(xml.Contains("<SVCURRENTCOMPANY>Demo Company</SVCURRENTCOMPANY>", StringComparison.Ordinal));
        Assert.IsTrue(xml.Contains("<LEDGERNAME>ABC Traders</LEDGERNAME><ISDEEMEDPOSITIVE>Yes</ISDEEMEDPOSITIVE><AMOUNT>-1000.00</AMOUNT>", StringComparison.Ordinal));
        Assert.IsTrue(xml.Contains("<LEDGERNAME>Sales Accounts</LEDGERNAME><ISDEEMEDPOSITIVE>No</ISDEEMEDPOSITIVE><AMOUNT>1000.00</AMOUNT>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void BuildLedgerImportRequest_TargetsAllMasters()
    {
        var ledger = new LedgerDraft
        {
            Name = "ABC Traders",
            Parent = "Sundry Debtors",
            Gstin = "29ABCDE1234F1Z5",
            GstRegistrationType = "Regular"
        };

        var xml = TallyXmlBuilder.BuildLedgerImportRequest(ledger, "Demo Company");

        Assert.IsTrue(xml.Contains("<REPORTNAME>All Masters</REPORTNAME>", StringComparison.Ordinal));
        Assert.IsTrue(xml.Contains("<LEDGER NAME=\"ABC Traders\"", StringComparison.Ordinal));
        Assert.IsTrue(xml.Contains("<PARENT>Sundry Debtors</PARENT>", StringComparison.Ordinal));
        Assert.IsTrue(xml.Contains("<PARTYGSTIN>29ABCDE1234F1Z5</PARTYGSTIN>", StringComparison.Ordinal));
    }
}
