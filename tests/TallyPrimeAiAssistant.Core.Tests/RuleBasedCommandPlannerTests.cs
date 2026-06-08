using Microsoft.VisualStudio.TestTools.UnitTesting;
using TallyPrimeAiAssistant.Core.Models;
using TallyPrimeAiAssistant.Core.Planning;

namespace TallyPrimeAiAssistant.Core.Tests;

[TestClass]
public sealed class RuleBasedCommandPlannerTests
{
    [TestMethod]
    public async Task CreatePlanAsync_DraftsSalesVoucherFromNaturalLanguage()
    {
        var planner = new RuleBasedCommandPlanner();
        var settings = new AssistantSettings { DefaultCompany = "Demo Company" };

        var plan = await planner.CreatePlanAsync("Create a sales invoice for ABC Traders for 10 laptops at Rs 45000 each", settings);

        Assert.AreEqual(AssistantToolKind.CreateVoucher, plan.ToolKind);
        Assert.IsTrue(plan.RequiresApproval);
        Assert.IsNotNull(plan.Voucher);
        Assert.AreEqual("ABC Traders", plan.Voucher.PartyLedgerName);
        Assert.AreEqual(450000m, plan.Voucher.TotalDebit);
        Assert.AreEqual(450000m, plan.Voucher.TotalCredit);
    }

    [TestMethod]
    public async Task CreatePlanAsync_DraftsLedgerCreation()
    {
        var planner = new RuleBasedCommandPlanner();
        var settings = new AssistantSettings { DefaultCompany = "Demo Company" };

        var plan = await planner.CreatePlanAsync("Create ledger ABC Traders under Sundry Debtors", settings);

        Assert.AreEqual(AssistantToolKind.CreateLedger, plan.ToolKind);
        Assert.IsTrue(plan.RequiresApproval);
        Assert.IsNotNull(plan.Ledger);
        Assert.AreEqual("ABC Traders", plan.Ledger.Name);
        Assert.AreEqual("Sundry Debtors", plan.Ledger.Parent);
    }
}
