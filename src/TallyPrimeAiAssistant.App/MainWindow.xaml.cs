using System.Windows;
using TallyPrimeAiAssistant.App.Services;
using TallyPrimeAiAssistant.App.ViewModels;
using TallyPrimeAiAssistant.Core.Planning;
using TallyPrimeAiAssistant.Core.Phase2.Banking;
using TallyPrimeAiAssistant.Core.Phase2.Inventory;
using TallyPrimeAiAssistant.Core.Phase2.Invoices;
using TallyPrimeAiAssistant.Core.Phase2.Tdl;
using TallyPrimeAiAssistant.Core.Services;
using TallyPrimeAiAssistant.Core.Tally;

namespace TallyPrimeAiAssistant.App;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        var paths = AppPaths.Create();
        var settingsStore = new JsonSettingsStore(paths.SettingsPath);
        var auditLog = new JsonAuditLogService(paths.AuditPath);
        var tallyClient = new TallyHttpClient();
        var planner = new HybridCommandPlanner();
        var toolExecutor = new ToolExecutor(tallyClient, auditLog);
        var duplicateInvoices = new DuplicateInvoiceService(paths.DuplicateInvoicesPath);
        var mappings = new LedgerItemMappingService(paths.LedgerItemMappingsPath);
        var invoiceWorkflow = new InvoiceOcrWorkflow(
            new TesseractCliOcrEngine(),
            new InvoiceParser(),
            new GstValidationService(),
            duplicateInvoices,
            mappings);

        _viewModel = new MainViewModel(
            settingsStore,
            planner,
            toolExecutor,
            auditLog,
            tallyClient,
            invoiceWorkflow,
            new InvoiceToVoucherConverter(),
            new BankReconciliationService(),
            new InventoryInsightService(),
            new TdlExtensionService(),
            paths);
        DataContext = _viewModel;

        Loaded += async (_, _) => await _viewModel.InitializeAsync();
    }
}
