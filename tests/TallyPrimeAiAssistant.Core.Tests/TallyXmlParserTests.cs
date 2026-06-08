using Microsoft.VisualStudio.TestTools.UnitTesting;
using TallyPrimeAiAssistant.Core.Tally;

namespace TallyPrimeAiAssistant.Core.Tests;

[TestClass]
public sealed class TallyXmlParserTests
{
    [TestMethod]
    public void ParseImportResult_ReadsSuccessCounts()
    {
        const string xml = """
                           <RESPONSE>
                             <CREATED>1</CREATED>
                             <ALTERED>0</ALTERED>
                             <DELETED>0</DELETED>
                             <ERRORS>0</ERRORS>
                           </RESPONSE>
                           """;

        var result = TallyXmlParser.ParseImportResult(xml);

        Assert.IsTrue(result.Success);
        Assert.AreEqual(1, result.Created);
        Assert.AreEqual(0, result.Errors);
    }

    [TestMethod]
    public void ParseImportResult_ReadsLineError()
    {
        const string xml = """
                           <RESPONSE>
                             <CREATED>0</CREATED>
                             <ERRORS>1</ERRORS>
                             <LINEERROR>Ledger does not exist</LINEERROR>
                           </RESPONSE>
                           """;

        var result = TallyXmlParser.ParseImportResult(xml);

        Assert.IsFalse(result.Success);
        Assert.AreEqual("Ledger does not exist", result.LineError);
    }

    [TestMethod]
    public void ParseLedgers_ReadsLedgerAttributesAndChildren()
    {
        const string xml = """
                           <ENVELOPE>
                             <BODY>
                               <DATA>
                                 <COLLECTION>
                                   <LEDGER NAME="Cash">
                                     <PARENT>Cash-in-Hand</PARENT>
                                     <CLOSINGBALANCE>1500.00</CLOSINGBALANCE>
                                   </LEDGER>
                                 </COLLECTION>
                               </DATA>
                             </BODY>
                           </ENVELOPE>
                           """;

        var ledgers = TallyXmlParser.ParseLedgers(xml);

        Assert.AreEqual(1, ledgers.Count);
        Assert.AreEqual("Cash", ledgers[0].Name);
        Assert.AreEqual("Cash-in-Hand", ledgers[0].Parent);
    }
}
