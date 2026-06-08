using TallyPrimeAiAssistant.Core.Models;

namespace TallyPrimeAiAssistant.Core.Phase2.Invoices;

public sealed class InvoiceToVoucherConverter
{
    public VoucherDraft Convert(InvoiceOcrResult invoice, InvoiceVoucherDirection direction, AssistantSettings settings)
    {
        var partyLedger = LedgerItemMappingService.GuessPartyLedger(invoice);
        var voucher = new VoucherDraft
        {
            VoucherType = direction == InvoiceVoucherDirection.Purchase ? "Purchase" : "Sales",
            Date = invoice.InvoiceDate ?? DateOnly.FromDateTime(DateTime.Today),
            VoucherNumber = invoice.InvoiceNumber,
            PartyLedgerName = partyLedger,
            Narration = BuildNarration(invoice, direction)
        };

        var taxable = invoice.TaxableAmount > 0
            ? invoice.TaxableAmount
            : Math.Max(0, invoice.TotalAmount - invoice.TaxAmount);

        if (direction == InvoiceVoucherDirection.Purchase)
        {
            voucher.LedgerLines.Add(new VoucherLedgerLine
            {
                LedgerName = PickPurchaseLedger(invoice, settings),
                Amount = taxable > 0 ? taxable : invoice.TotalAmount,
                IsDebit = true
            });
            AddTaxLines(voucher, invoice, settings, isPurchase: true);
            voucher.LedgerLines.Add(new VoucherLedgerLine
            {
                LedgerName = partyLedger,
                Amount = TotalForVoucher(invoice, taxable),
                IsDebit = false,
                BillReference = invoice.InvoiceNumber
            });
        }
        else
        {
            voucher.LedgerLines.Add(new VoucherLedgerLine
            {
                LedgerName = partyLedger,
                Amount = TotalForVoucher(invoice, taxable),
                IsDebit = true,
                BillReference = invoice.InvoiceNumber
            });
            voucher.LedgerLines.Add(new VoucherLedgerLine
            {
                LedgerName = PickSalesLedger(invoice, settings),
                Amount = taxable > 0 ? taxable : invoice.TotalAmount,
                IsDebit = false
            });
            AddTaxLines(voucher, invoice, settings, isPurchase: false);
        }

        return voucher;
    }

    private static void AddTaxLines(VoucherDraft voucher, InvoiceOcrResult invoice, AssistantSettings settings, bool isPurchase)
    {
        AddTaxLine(voucher, invoice.CgstAmount, isPurchase ? settings.Ledgers.DefaultInputCgstLedger : settings.Ledgers.DefaultOutputCgstLedger, isPurchase);
        AddTaxLine(voucher, invoice.SgstAmount, isPurchase ? settings.Ledgers.DefaultInputSgstLedger : settings.Ledgers.DefaultOutputSgstLedger, isPurchase);
        AddTaxLine(voucher, invoice.IgstAmount, isPurchase ? settings.Ledgers.DefaultInputIgstLedger : settings.Ledgers.DefaultOutputIgstLedger, isPurchase);
    }

    private static void AddTaxLine(VoucherDraft voucher, decimal amount, string ledgerName, bool isPurchase)
    {
        if (amount <= 0)
        {
            return;
        }

        voucher.LedgerLines.Add(new VoucherLedgerLine
        {
            LedgerName = ledgerName,
            Amount = amount,
            IsDebit = isPurchase
        });
    }

    private static decimal TotalForVoucher(InvoiceOcrResult invoice, decimal taxable)
    {
        if (invoice.TotalAmount > 0)
        {
            return invoice.TotalAmount;
        }

        return taxable + invoice.TaxAmount;
    }

    private static string PickPurchaseLedger(InvoiceOcrResult invoice, AssistantSettings settings)
    {
        return invoice.Items.Select(item => item.MappedLedger).FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))
               ?? settings.Ledgers.DefaultPurchaseLedger;
    }

    private static string PickSalesLedger(InvoiceOcrResult invoice, AssistantSettings settings)
    {
        return invoice.Items.Select(item => item.MappedLedger).FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))
               ?? settings.Ledgers.DefaultSalesLedger;
    }

    private static string BuildNarration(InvoiceOcrResult invoice, InvoiceVoucherDirection direction)
    {
        var prefix = direction == InvoiceVoucherDirection.Purchase ? "OCR purchase invoice" : "OCR sales invoice";
        return $"{prefix} {invoice.InvoiceNumber} from {Path.GetFileName(invoice.SourcePath)}".Trim();
    }
}
