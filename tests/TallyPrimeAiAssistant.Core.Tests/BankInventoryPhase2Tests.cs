using Microsoft.VisualStudio.TestTools.UnitTesting;
using TallyPrimeAiAssistant.Core.Models;
using TallyPrimeAiAssistant.Core.Phase2.Banking;
using TallyPrimeAiAssistant.Core.Phase2.Inventory;
using TallyPrimeAiAssistant.Core.Tally;

namespace TallyPrimeAiAssistant.Core.Tests;

[TestClass]
public sealed class BankInventoryPhase2Tests
{
    [TestMethod]
    public async Task BankStatementParser_ParsesDebitCreditCsv()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".csv");
        await File.WriteAllTextAsync(path, """
                                           Date,Description,Reference,Debit,Credit,Balance
                                           05/05/2026,Rent payment,UTR123,10000,,90000
                                           06/05/2026,Customer receipt,UTR124,,25000,115000
                                           """);

        try
        {
            var result = await new BankReconciliationService().ReconcileCsvAsync(path, new AssistantSettings());

            Assert.AreEqual(2, result.Entries.Count);
            Assert.AreEqual(1, result.PaymentSuggestions);
            Assert.AreEqual(1, result.ReceiptSuggestions);
            Assert.AreEqual("Payment", result.Entries[0].SuggestedVoucherType);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public async Task BankReconciliationService_MatchesExistingVoucherByDateAndAmount()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".csv");
        await File.WriteAllTextAsync(path, """
                                           Date,Description,Reference,Debit,Credit,Balance
                                           05/05/2026,Rent payment,UTR123,10000,,90000
                                           """);

        try
        {
            var existing = new[]
            {
                new BankVoucherSummary
                {
                    Date = new DateOnly(2026, 5, 5),
                    VoucherType = "Payment",
                    VoucherNumber = "12",
                    PartyLedgerName = "Rent",
                    Amount = 10000m
                }
            };
            var result = await new BankReconciliationService().ReconcileCsvAsync(path, new AssistantSettings(), existing);

            Assert.AreEqual("Matched", result.Entries[0].MatchStatus);
            Assert.AreEqual(1, result.MatchedEntries);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public void InventoryInsightService_FlagsLowStock()
    {
        var service = new InventoryInsightService();
        var result = service.BuildInsights([
            new StockItemInfo { Name = "Laptop", ClosingQuantity = 2, ReorderLevel = 5 }
        ]);

        Assert.AreEqual(1, result.Insights.Count);
        Assert.AreEqual("Warning", result.Insights[0].Severity);
    }

    [TestMethod]
    public void TallyXmlParser_ParseStockItems_ReadsClosingQuantity()
    {
        const string xml = """
                           <ENVELOPE>
                             <BODY>
                               <DATA>
                                 <COLLECTION>
                                   <STOCKITEM NAME="Laptop">
                                     <PARENT>Electronics</PARENT>
                                     <BASEUNITS>Nos</BASEUNITS>
                                     <CLOSINGBALANCE>2 Nos</CLOSINGBALANCE>
                                     <CLOSINGVALUE>90000.00</CLOSINGVALUE>
                                     <REORDERLEVEL>5 Nos</REORDERLEVEL>
                                   </STOCKITEM>
                                 </COLLECTION>
                               </DATA>
                             </BODY>
                           </ENVELOPE>
                           """;

        var items = TallyXmlParser.ParseStockItems(xml);

        Assert.AreEqual(1, items.Count);
        Assert.AreEqual("Laptop", items[0].Name);
        Assert.AreEqual(2m, items[0].ClosingQuantity);
        Assert.AreEqual(5m, items[0].ReorderLevel);
    }

    [TestMethod]
    public void TallyXmlParser_ParseVoucherSummaries_ReadsVoucherAmount()
    {
        const string xml = """
                           <ENVELOPE>
                             <BODY>
                               <DATA>
                                 <VOUCHER>
                                   <DATE>20260505</DATE>
                                   <VOUCHERTYPENAME>Payment</VOUCHERTYPENAME>
                                   <VOUCHERNUMBER>12</VOUCHERNUMBER>
                                   <PARTYLEDGERNAME>Rent</PARTYLEDGERNAME>
                                   <ALLLEDGERENTRIES.LIST>
                                     <AMOUNT>-10000.00</AMOUNT>
                                   </ALLLEDGERENTRIES.LIST>
                                 </VOUCHER>
                               </DATA>
                             </BODY>
                           </ENVELOPE>
                           """;

        var vouchers = TallyXmlParser.ParseVoucherSummaries(xml);

        Assert.AreEqual(1, vouchers.Count);
        Assert.AreEqual("Payment", vouchers[0].VoucherType);
        Assert.AreEqual(10000m, vouchers[0].Amount);
    }
}
