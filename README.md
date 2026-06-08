# TallyPrime AI Assistant

Windows desktop assistant for working with an installed TallyPrime instance through the local XML/HTTP integration endpoint. The app is built as a .NET WPF desktop application with a separate core library for Tally XML generation, response parsing, intent planning, approval checks, and audit logging.

## Current MVP

- Connects to a local TallyPrime endpoint, defaulting to `http://localhost:9000`.
- Lists companies and ledgers exposed by TallyPrime.
- Exports common reports such as Trial Balance, Balance Sheet, Profit and Loss, Bills Receivable, Bills Payable, Sales Register, Purchase Register, Cash Book, and Day Book.
- Drafts ledger creation requests from natural language.
- Drafts Sales, Purchase, Receipt, Payment, and Journal-style vouchers from natural language.
- Requires approval before write operations.
- Allows editing pending ledger and voucher details before approval.
- Writes JSONL audit records for every executed action.
- Includes an optional OpenAI-compatible planner switch. Without credentials, it uses the deterministic local planner.
- Adds phase-2 tabs for OCR invoice entry, duplicate detection, ledger/item mapping, GST checks, bank CSV reconciliation, inventory intelligence, and custom TDL export.

## Solution Layout

```text
src/
  TallyPrimeAiAssistant.App/      WPF desktop app
  TallyPrimeAiAssistant.Core/     Tally connector, planner, models, audit services
tests/
  TallyPrimeAiAssistant.Core.Tests/
docs/
  architecture.md
  phase-2-features.md
  tally-integration.md
scripts/
  build.ps1
  run.ps1
```

## Requirements

- Windows 10 or Windows 11.
- TallyPrime installed and running.
- .NET 8 SDK.
- Visual Studio 2022, JetBrains Rider, or the `dotnet` CLI.

## TallyPrime Setup

1. Open TallyPrime.
2. Load the company you want the assistant to use.
3. Enable the local integration server/XML interface in TallyPrime and keep the port as `9000`, or update the app settings to match your configured port.
4. Keep TallyPrime open while using the assistant.

## Build

From PowerShell on Windows:

```powershell
.\scripts\build.ps1
```

Or manually:

```powershell
dotnet restore .\TallyPrimeAiAssistant.sln
dotnet build .\TallyPrimeAiAssistant.sln -c Release
dotnet test .\TallyPrimeAiAssistant.sln -c Release
```

## Run

```powershell
.\scripts\run.ps1
```

Or:

```powershell
dotnet run --project .\src\TallyPrimeAiAssistant.App\TallyPrimeAiAssistant.App.csproj
```

## First Use

1. Launch the app.
2. Set host, port, and default company in the left panel.
3. Click **Check Connection**.
4. Try read-only commands first:
   - `List companies`
   - `List ledgers`
   - `Show trial balance`
   - `Show outstanding receivables`
5. Try write drafts:
   - `Create ledger ABC Traders under Sundry Debtors`
   - `Create a sales invoice for ABC Traders for 10 laptops at Rs 45000 each`
6. Review and edit the pending action, then approve it.

## Phase 2 Use

Invoice OCR:

1. Install Tesseract OCR and Poppler on Windows, or set their executable paths in the app.
2. Open the **Invoice OCR** tab.
3. Upload a PDF/image invoice.
4. Review party, GSTIN, invoice number, items, tax, total, duplicate status, and GST checks.
5. Create a Purchase or Sales voucher draft and approve it from the shared approval panel.

Bank reconciliation:

1. Open the **Bank** tab.
2. Import a CSV bank statement.
3. Review suggested Payment/Receipt rows and counterparty ledgers.
4. Create a voucher draft from the selected row.

Inventory:

1. Set the default company.
2. Open the **Inventory** tab.
3. Click **Refresh** to read stock items from TallyPrime.

TDL:

1. Open the **TDL** tab.
2. Export helper TDL files.
3. Load the generated TDL files in TallyPrime when you want richer custom collections.

## Safety Model

The assistant follows a tool-based pattern. Natural language is converted into a typed plan, and write plans require explicit approval by default. TallyPrime remains the source of truth. The app logs the request, selected tool, generated XML, Tally response, and success/failure state in:

```text
%APPDATA%\TallyPrimeAiAssistant\audit.jsonl
```

Settings are stored in:

```text
%APPDATA%\TallyPrimeAiAssistant\settings.json
```

## Important Notes

- OCR voucher creation currently creates accounting voucher lines. Full inventory allocation XML for stock-item invoices remains a deeper production hardening task.
- Ledger names such as `Sales Accounts`, `Purchase Accounts`, and `Bank Accounts` are defaults. Edit them in the pending approval panel if your Tally company uses different ledger names.
- The cloud planner is optional. If enabled, it only produces a typed plan; the app still validates and requires approval before writes.
