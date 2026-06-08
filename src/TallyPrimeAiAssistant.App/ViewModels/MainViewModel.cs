using System.Collections.ObjectModel;
using Microsoft.Win32;
using TallyPrimeAiAssistant.App.Services;
using TallyPrimeAiAssistant.Core.Models;
using TallyPrimeAiAssistant.Core.Planning;
using TallyPrimeAiAssistant.Core.Phase2.Banking;
using TallyPrimeAiAssistant.Core.Phase2.Inventory;
using TallyPrimeAiAssistant.Core.Phase2.Invoices;
using TallyPrimeAiAssistant.Core.Phase2.Tdl;
using TallyPrimeAiAssistant.Core.Services;
using TallyPrimeAiAssistant.Core.Tally;

namespace TallyPrimeAiAssistant.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly JsonSettingsStore _settingsStore;
    private readonly IAiCommandPlanner _planner;
    private readonly ToolExecutor _toolExecutor;
    private readonly IAuditLogService _auditLog;
    private readonly ITallyClient _tallyClient;
    private readonly InvoiceOcrWorkflow _invoiceOcrWorkflow;
    private readonly InvoiceToVoucherConverter _invoiceConverter;
    private readonly BankReconciliationService _bankReconciliation;
    private readonly InventoryInsightService _inventoryInsights;
    private readonly TdlExtensionService _tdlExtensions;
    private readonly AppPaths _paths;
    private AssistantSettings _settings = new();
    private string _userInput = string.Empty;
    private string _statusText = "Not checked";
    private bool _isConnected;
    private bool _isBusy;
    private AssistantPlan? _pendingPlan;
    private InvoiceOcrResult? _currentInvoice;
    private BankReconciliationResult? _bankResult;
    private BankStatementEntry? _selectedBankEntry;
    private InventoryInsightResult? _inventoryResult;
    private string _tdlExportMessage = string.Empty;
    private string _pendingUserText = string.Empty;
    private InvoiceOcrResult? _invoiceToRegisterAfterApproval;

    public MainViewModel(
        JsonSettingsStore settingsStore,
        IAiCommandPlanner planner,
        ToolExecutor toolExecutor,
        IAuditLogService auditLog,
        ITallyClient tallyClient,
        InvoiceOcrWorkflow invoiceOcrWorkflow,
        InvoiceToVoucherConverter invoiceConverter,
        BankReconciliationService bankReconciliation,
        InventoryInsightService inventoryInsights,
        TdlExtensionService tdlExtensions,
        AppPaths paths)
    {
        _settingsStore = settingsStore;
        _planner = planner;
        _toolExecutor = toolExecutor;
        _auditLog = auditLog;
        _tallyClient = tallyClient;
        _invoiceOcrWorkflow = invoiceOcrWorkflow;
        _invoiceConverter = invoiceConverter;
        _bankReconciliation = bankReconciliation;
        _inventoryInsights = inventoryInsights;
        _tdlExtensions = tdlExtensions;
        _paths = paths;

        SendCommand = new AsyncRelayCommand(SendAsync, _ => !IsBusy);
        CheckConnectionCommand = new AsyncRelayCommand(_ => CheckConnectionAsync(), _ => !IsBusy);
        SaveSettingsCommand = new AsyncRelayCommand(_ => SaveSettingsAsync(), _ => !IsBusy);
        ApproveCommand = new AsyncRelayCommand(_ => ApprovePendingAsync(), _ => HasPendingPlan && !IsBusy);
        RejectCommand = new RelayCommand(_ => RejectPending(), _ => HasPendingPlan && !IsBusy);
        QuickCommand = new AsyncRelayCommand(SendQuickCommandAsync, _ => !IsBusy);
        UploadInvoiceCommand = new AsyncRelayCommand(_ => UploadInvoiceAsync(), _ => !IsBusy);
        ConvertInvoiceToPurchaseCommand = new AsyncRelayCommand(_ => ConvertInvoiceAsync(InvoiceVoucherDirection.Purchase), _ => CurrentInvoice is not null && !IsBusy);
        ConvertInvoiceToSalesCommand = new AsyncRelayCommand(_ => ConvertInvoiceAsync(InvoiceVoucherDirection.Sales), _ => CurrentInvoice is not null && !IsBusy);
        RegisterInvoiceCommand = new AsyncRelayCommand(_ => RegisterCurrentInvoiceAsync(), _ => CurrentInvoice is not null && !IsBusy);
        ImportBankStatementCommand = new AsyncRelayCommand(_ => ImportBankStatementAsync(), _ => !IsBusy);
        CreateBankVoucherCommand = new AsyncRelayCommand(_ => CreateBankVoucherDraftAsync(), _ => SelectedBankEntry is not null && !IsBusy);
        RefreshInventoryCommand = new AsyncRelayCommand(_ => RefreshInventoryAsync(), _ => !IsBusy);
        ExportTdlCommand = new AsyncRelayCommand(_ => ExportTdlAsync(), _ => !IsBusy);

        QuickPrompts =
        [
            "Check TallyPrime connection",
            "List companies",
            "List ledgers",
            "Show trial balance",
            "Show outstanding receivables",
            "Show sales register",
            "Show inventory insights"
        ];
    }

    public AssistantSettings Settings
    {
        get => _settings;
        private set => SetProperty(ref _settings, value);
    }

    public ObservableCollection<ChatMessageViewModel> Messages { get; } = new();
    public ObservableCollection<AuditItemViewModel> AuditItems { get; } = new();
    public IReadOnlyList<string> QuickPrompts { get; }

    public string UserInput
    {
        get => _userInput;
        set => SetProperty(ref _userInput, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public bool IsConnected
    {
        get => _isConnected;
        private set => SetProperty(ref _isConnected, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RaiseCommandStates();
            }
        }
    }

    public AssistantPlan? PendingPlan
    {
        get => _pendingPlan;
        private set
        {
            if (SetProperty(ref _pendingPlan, value))
            {
                OnPropertyChanged(nameof(HasPendingPlan));
                OnPropertyChanged(nameof(HasPendingVoucher));
                OnPropertyChanged(nameof(HasPendingLedger));
                RaiseCommandStates();
            }
        }
    }

    public bool HasPendingPlan => PendingPlan is not null;
    public bool HasPendingVoucher => PendingPlan?.Voucher is not null;
    public bool HasPendingLedger => PendingPlan?.Ledger is not null;
    public bool HasInvoice => CurrentInvoice is not null;
    public bool HasBankResult => BankResult is not null;
    public bool HasInventoryResult => InventoryResult is not null;

    public AsyncRelayCommand SendCommand { get; }
    public AsyncRelayCommand CheckConnectionCommand { get; }
    public AsyncRelayCommand SaveSettingsCommand { get; }
    public AsyncRelayCommand ApproveCommand { get; }
    public RelayCommand RejectCommand { get; }
    public AsyncRelayCommand QuickCommand { get; }
    public AsyncRelayCommand UploadInvoiceCommand { get; }
    public AsyncRelayCommand ConvertInvoiceToPurchaseCommand { get; }
    public AsyncRelayCommand ConvertInvoiceToSalesCommand { get; }
    public AsyncRelayCommand RegisterInvoiceCommand { get; }
    public AsyncRelayCommand ImportBankStatementCommand { get; }
    public AsyncRelayCommand CreateBankVoucherCommand { get; }
    public AsyncRelayCommand RefreshInventoryCommand { get; }
    public AsyncRelayCommand ExportTdlCommand { get; }

    public InvoiceOcrResult? CurrentInvoice
    {
        get => _currentInvoice;
        private set
        {
            if (SetProperty(ref _currentInvoice, value))
            {
                OnPropertyChanged(nameof(HasInvoice));
                RaiseCommandStates();
            }
        }
    }

    public BankReconciliationResult? BankResult
    {
        get => _bankResult;
        private set
        {
            if (SetProperty(ref _bankResult, value))
            {
                OnPropertyChanged(nameof(HasBankResult));
            }
        }
    }

    public BankStatementEntry? SelectedBankEntry
    {
        get => _selectedBankEntry;
        set
        {
            if (SetProperty(ref _selectedBankEntry, value))
            {
                RaiseCommandStates();
            }
        }
    }

    public InventoryInsightResult? InventoryResult
    {
        get => _inventoryResult;
        private set
        {
            if (SetProperty(ref _inventoryResult, value))
            {
                OnPropertyChanged(nameof(HasInventoryResult));
            }
        }
    }

    public string TdlExportMessage
    {
        get => _tdlExportMessage;
        private set => SetProperty(ref _tdlExportMessage, value);
    }

    public async Task InitializeAsync()
    {
        Settings = await _settingsStore.LoadAsync();
        Messages.Add(new ChatMessageViewModel
        {
            Sender = "Assistant",
            Text = "Ready. Connect to TallyPrime, set the company, then ask for reports or draft accounting actions.",
            IsUser = false
        });

        await RefreshAuditAsync();
    }

    private async Task SendQuickCommandAsync(object? parameter)
    {
        if (parameter is string prompt)
        {
            if (prompt.Equals("Show inventory insights", StringComparison.OrdinalIgnoreCase))
            {
                await RefreshInventoryAsync();
                return;
            }

            UserInput = prompt;
            await SendAsync(null);
        }
    }

    private async Task SendAsync(object? _)
    {
        var input = UserInput.Trim();
        if (string.IsNullOrWhiteSpace(input))
        {
            return;
        }

        UserInput = string.Empty;
        Messages.Add(new ChatMessageViewModel { Sender = "You", Text = input, IsUser = true });

        IsBusy = true;
        try
        {
            var plan = await _planner.CreatePlanAsync(input, Settings);
            if (plan.ToolKind == AssistantToolKind.None)
            {
                Messages.Add(new ChatMessageViewModel { Sender = "Assistant", Text = plan.Summary, IsUser = false });
                return;
            }

            if (plan.RequiresApproval)
            {
                PendingPlan = plan;
                _pendingUserText = input;
                Messages.Add(new ChatMessageViewModel
                {
                    Sender = "Assistant",
                    Text = BuildPreviewText(plan),
                    IsUser = false
                });
                return;
            }

            var result = await _toolExecutor.ExecuteAsync(plan, Settings, input);
            IsConnected = result.Success || plan.ToolKind != AssistantToolKind.CheckConnection ? IsConnected : false;
            if (plan.ToolKind == AssistantToolKind.CheckConnection)
            {
                IsConnected = result.Success;
                StatusText = result.Success ? "Connected" : "Connection failed";
            }

            Messages.Add(new ChatMessageViewModel { Sender = "Assistant", Text = result.UserMessage, IsUser = false });
            await RefreshAuditAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task CheckConnectionAsync()
    {
        UserInput = "Check TallyPrime connection";
        await SendAsync(null);
    }

    private async Task SaveSettingsAsync()
    {
        IsBusy = true;
        try
        {
            await _settingsStore.SaveAsync(Settings);
            StatusText = "Settings saved";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ApprovePendingAsync()
    {
        if (PendingPlan is null)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _toolExecutor.ExecuteAsync(PendingPlan, Settings, _pendingUserText, approved: true);
            Messages.Add(new ChatMessageViewModel
            {
                Sender = "Assistant",
                Text = result.UserMessage,
                IsUser = false
            });

            if (result.Success && _invoiceToRegisterAfterApproval is not null)
            {
                await _invoiceOcrWorkflow.RegisterDuplicateKeyAsync(_invoiceToRegisterAfterApproval);
                _invoiceToRegisterAfterApproval = null;
            }

            PendingPlan = null;
            _pendingUserText = string.Empty;
            await RefreshAuditAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void RejectPending()
    {
        if (PendingPlan is null)
        {
            return;
        }

        Messages.Add(new ChatMessageViewModel
        {
            Sender = "Assistant",
            Text = $"Rejected: {PendingPlan.Title}",
            IsUser = false
        });
        PendingPlan = null;
        _pendingUserText = string.Empty;
        _invoiceToRegisterAfterApproval = null;
    }

    private async Task UploadInvoiceAsync()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select invoice PDF or image",
            Filter = "Invoices|*.pdf;*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff;*.webp;*.txt|All files|*.*"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        IsBusy = true;
        try
        {
            CurrentInvoice = await _invoiceOcrWorkflow.ExtractAsync(dialog.FileName, Settings);
            var status = CurrentInvoice.HasCriticalIssues
                ? "Invoice extracted with issues that need review."
                : "Invoice extracted and ready for review.";
            Messages.Add(new ChatMessageViewModel { Sender = "Assistant", Text = status, IsUser = false });
        }
        finally
        {
            IsBusy = false;
        }
    }

    private Task ConvertInvoiceAsync(InvoiceVoucherDirection direction)
    {
        if (CurrentInvoice is null)
        {
            return Task.CompletedTask;
        }

        CurrentInvoice.GstChecks.Clear();
        foreach (var check in new GstValidationService().Validate(CurrentInvoice))
        {
            CurrentInvoice.GstChecks.Add(check);
        }

        if (CurrentInvoice.IsDuplicate && !string.IsNullOrWhiteSpace(CurrentInvoice.DuplicateMessage))
        {
            CurrentInvoice.GstChecks.Add(new GstCheckMessage { Severity = GstCheckSeverity.Error, Message = CurrentInvoice.DuplicateMessage });
        }

        var voucher = _invoiceConverter.Convert(CurrentInvoice, direction, Settings);
        PendingPlan = new AssistantPlan
        {
            ToolKind = AssistantToolKind.CreateVoucher,
            Title = $"Create {voucher.VoucherType} voucher from OCR invoice",
            Summary = $"{voucher.VoucherType} voucher drafted from {Path.GetFileName(CurrentInvoice.SourcePath)}. Review ledger mappings and GST lines before approval.",
            RequiresApproval = true,
            CompanyName = Settings.DefaultCompany,
            Voucher = voucher
        };

        PendingPlan.Fields.Add(new PlanField { Name = "Action", Value = PendingPlan.ToolKind.ToString() });
        PendingPlan.Fields.Add(new PlanField { Name = "Company", Value = PendingPlan.CompanyName });
        PendingPlan.Fields.Add(new PlanField { Name = "Invoice", Value = CurrentInvoice.InvoiceNumber });
        PendingPlan.Fields.Add(new PlanField { Name = "Party", Value = CurrentInvoice.PartyName });
        PendingPlan.Fields.Add(new PlanField { Name = "Total", Value = CurrentInvoice.TotalAmount.ToString("0.00") });

        _pendingUserText = $"OCR {voucher.VoucherType} voucher from {CurrentInvoice.SourcePath}";
        _invoiceToRegisterAfterApproval = CurrentInvoice;
        Messages.Add(new ChatMessageViewModel { Sender = "Assistant", Text = BuildPreviewText(PendingPlan), IsUser = false });
        return Task.CompletedTask;
    }

    private async Task RegisterCurrentInvoiceAsync()
    {
        if (CurrentInvoice is null)
        {
            return;
        }

        IsBusy = true;
        try
        {
            await _invoiceOcrWorkflow.RegisterDuplicateKeyAsync(CurrentInvoice);
            CurrentInvoice.IsDuplicate = false;
            CurrentInvoice.DuplicateMessage = "Registered in duplicate invoice registry.";
            OnPropertyChanged(nameof(CurrentInvoice));
            Messages.Add(new ChatMessageViewModel { Sender = "Assistant", Text = "Invoice duplicate key registered.", IsUser = false });
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ImportBankStatementAsync()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select bank statement CSV",
            Filter = "CSV files|*.csv|All files|*.*"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var existingVouchers = await TryLoadDayBookVoucherSummariesAsync();
            BankResult = await _bankReconciliation.ReconcileCsvAsync(dialog.FileName, Settings, existingVouchers);
            SelectedBankEntry = BankResult.Entries.FirstOrDefault();
            Messages.Add(new ChatMessageViewModel
            {
                Sender = "Assistant",
                Text = $"Loaded {BankResult.Entries.Count} bank statement entries for reconciliation.",
                IsUser = false
            });
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task<IReadOnlyList<BankVoucherSummary>> TryLoadDayBookVoucherSummariesAsync()
    {
        if (string.IsNullOrWhiteSpace(Settings.DefaultCompany))
        {
            return [];
        }

        try
        {
            var (_, response) = await _tallyClient.ExportReportAsync(Settings.Tally, Settings.DefaultCompany, "Day Book");
            return TallyXmlParser.ParseVoucherSummaries(response);
        }
        catch
        {
            return [];
        }
    }

    private Task CreateBankVoucherDraftAsync()
    {
        if (SelectedBankEntry is null)
        {
            return Task.CompletedTask;
        }

        var voucher = _bankReconciliation.CreateVoucherDraft(SelectedBankEntry, Settings);
        PendingPlan = new AssistantPlan
        {
            ToolKind = AssistantToolKind.CreateVoucher,
            Title = $"Create {voucher.VoucherType} voucher from bank statement",
            Summary = $"{voucher.VoucherType} voucher drafted for {SelectedBankEntry.Description}. Review ledger and amount before approval.",
            RequiresApproval = true,
            CompanyName = Settings.DefaultCompany,
            Voucher = voucher
        };
        PendingPlan.Fields.Add(new PlanField { Name = "Action", Value = PendingPlan.ToolKind.ToString() });
        PendingPlan.Fields.Add(new PlanField { Name = "Company", Value = PendingPlan.CompanyName });
        PendingPlan.Fields.Add(new PlanField { Name = "Date", Value = SelectedBankEntry.Date.ToString("yyyy-MM-dd") });
        PendingPlan.Fields.Add(new PlanField { Name = "Amount", Value = SelectedBankEntry.Amount.ToString("0.00") });

        _pendingUserText = $"Bank reconciliation voucher for {SelectedBankEntry.Description}";
        Messages.Add(new ChatMessageViewModel { Sender = "Assistant", Text = BuildPreviewText(PendingPlan), IsUser = false });
        return Task.CompletedTask;
    }

    private async Task RefreshInventoryAsync()
    {
        if (string.IsNullOrWhiteSpace(Settings.DefaultCompany))
        {
            Messages.Add(new ChatMessageViewModel { Sender = "Assistant", Text = "Set a default company before refreshing inventory insights.", IsUser = false });
            return;
        }

        IsBusy = true;
        try
        {
            var stockItems = await _tallyClient.ListStockItemsAsync(Settings.Tally, Settings.DefaultCompany);
            InventoryResult = _inventoryInsights.BuildInsights(stockItems);
            Messages.Add(new ChatMessageViewModel
            {
                Sender = "Assistant",
                Text = $"Inventory refresh complete. {InventoryResult.Items.Count} stock items reviewed and {InventoryResult.Insights.Count} insights generated.",
                IsUser = false
            });
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ExportTdlAsync()
    {
        IsBusy = true;
        try
        {
            var paths = await _tdlExtensions.ExportAllAsync(_paths.TdlDirectory);
            TdlExportMessage = "Exported TDL files:" + Environment.NewLine + string.Join(Environment.NewLine, paths);
            Messages.Add(new ChatMessageViewModel { Sender = "Assistant", Text = TdlExportMessage, IsUser = false });
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RefreshAuditAsync()
    {
        var records = await _auditLog.ReadRecentAsync(12);
        AuditItems.Clear();
        foreach (var record in records)
        {
            AuditItems.Add(new AuditItemViewModel
            {
                Time = record.Timestamp.ToLocalTime().ToString("dd MMM HH:mm"),
                Title = record.PlanTitle,
                Result = record.Success ? "Success" : "Failed"
            });
        }
    }

    private static string BuildPreviewText(AssistantPlan plan)
    {
        var lines = new List<string>
        {
            plan.Summary,
            string.Empty,
            "Review the pending action before approving it."
        };

        if (plan.Voucher is not null)
        {
            lines.Add($"Debit total: {plan.Voucher.TotalDebit:0.00}");
            lines.Add($"Credit total: {plan.Voucher.TotalCredit:0.00}");
            lines.Add(plan.Voucher.IsBalanced ? "Voucher is balanced." : "Voucher is not balanced.");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private void RaiseCommandStates()
    {
        SendCommand.RaiseCanExecuteChanged();
        CheckConnectionCommand.RaiseCanExecuteChanged();
        SaveSettingsCommand.RaiseCanExecuteChanged();
        ApproveCommand.RaiseCanExecuteChanged();
        RejectCommand.RaiseCanExecuteChanged();
        QuickCommand.RaiseCanExecuteChanged();
        UploadInvoiceCommand.RaiseCanExecuteChanged();
        ConvertInvoiceToPurchaseCommand.RaiseCanExecuteChanged();
        ConvertInvoiceToSalesCommand.RaiseCanExecuteChanged();
        RegisterInvoiceCommand.RaiseCanExecuteChanged();
        ImportBankStatementCommand.RaiseCanExecuteChanged();
        CreateBankVoucherCommand.RaiseCanExecuteChanged();
        RefreshInventoryCommand.RaiseCanExecuteChanged();
        ExportTdlCommand.RaiseCanExecuteChanged();
    }
}
