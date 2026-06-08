using Microsoft.VisualStudio.TestTools.UnitTesting;
using TallyPrimeAiAssistant.Core.Models;
using TallyPrimeAiAssistant.Core.Phase2.Invoices;

namespace TallyPrimeAiAssistant.Core.Tests;

[TestClass]
public sealed class InvoicePhase2Tests
{
    [TestMethod]
    public void InvoiceParser_ExtractsCoreFieldsFromOcrText()
    {
        var parser = new InvoiceParser();
        var extraction = new OcrExtractionResult
        {
            SourcePath = "invoice.txt",
            EngineName = "test",
            MeanConfidence = 0.90m,
            Success = true,
            RawText = """
                      Supplier: ABC Traders Pvt Ltd
                      GSTIN: 29ABCDE1234F1Z5
                      Invoice No: INV-1001
                      Date: 05/05/2026
                      Laptop 847130 10 45000 450000
                      Taxable Amount: 450000
                      CGST: 40500
                      SGST: 40500
                      Grand Total: 531000
                      """
        };

        var invoice = parser.Parse(extraction);

        Assert.AreEqual("ABC Traders Pvt Ltd", invoice.PartyName);
        Assert.AreEqual("29ABCDE1234F1Z5", invoice.PartyGstin);
        Assert.AreEqual("INV-1001", invoice.InvoiceNumber);
        Assert.AreEqual(450000m, invoice.TaxableAmount);
        Assert.AreEqual(531000m, invoice.TotalAmount);
        Assert.AreEqual(1, invoice.Items.Count);
    }

    [TestMethod]
    public void InvoiceToVoucherConverter_CreatesBalancedPurchaseVoucher()
    {
        var invoice = new InvoiceOcrResult
        {
            PartyName = "ABC Traders",
            InvoiceNumber = "INV-1001",
            TaxableAmount = 1000m,
            CgstAmount = 90m,
            SgstAmount = 90m,
            TotalAmount = 1180m
        };

        var voucher = new InvoiceToVoucherConverter().Convert(invoice, InvoiceVoucherDirection.Purchase, new AssistantSettings());

        Assert.AreEqual("Purchase", voucher.VoucherType);
        Assert.IsTrue(voucher.IsBalanced);
        Assert.AreEqual(1180m, voucher.TotalDebit);
        Assert.AreEqual(1180m, voucher.TotalCredit);
    }

    [TestMethod]
    public void GstValidationService_FlagsInvalidGstin()
    {
        var invoice = new InvoiceOcrResult
        {
            PartyName = "ABC Traders",
            PartyGstin = "BADGSTIN",
            InvoiceNumber = "INV-1001",
            TaxableAmount = 1000m,
            CgstAmount = 90m,
            SgstAmount = 90m,
            TotalAmount = 1180m
        };

        var checks = new GstValidationService().Validate(invoice);

        Assert.IsTrue(checks.Any(check => check.Severity == GstCheckSeverity.Error));
    }
}
