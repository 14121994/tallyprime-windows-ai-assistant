# Architecture

## Goals

The assistant is designed as a local Windows desktop copilot for TallyPrime. It should improve speed and reduce repetitive accounting work without bypassing TallyPrime's accounting controls.

## Main Components

```mermaid
flowchart LR
    User["User"] --> WPF["WPF Desktop App"]
    WPF --> Planner["Intent Planner"]
    Planner --> Tools["Typed Tool Plan"]
    Tools --> Approval["Approval Preview"]
    Approval --> Executor["Tool Executor"]
    Executor --> TallyClient["Tally HTTP/XML Client"]
    TallyClient --> Tally["TallyPrime Local Server"]
    Executor --> Audit["JSONL Audit Log"]
```

Phase 2 adds these side workflows:

```mermaid
flowchart LR
    Invoice["PDF/Image Invoice"] --> OCR["OCR Engine"]
    OCR --> Parser["Invoice Parser"]
    Parser --> GST["GST Checks"]
    Parser --> Duplicates["Duplicate Registry"]
    Parser --> Mapping["Ledger/Item Mapping"]
    Mapping --> Draft["Voucher Draft"]
    Draft --> Approval["Approval Preview"]

    BankCsv["Bank CSV"] --> Reconcile["Bank Reconciliation"]
    Reconcile --> BankDraft["Payment/Receipt Draft"]

    TallyStock["Tally Stock Items"] --> Inventory["Inventory Insights"]
```

## Projects

`TallyPrimeAiAssistant.App`

The WPF desktop shell. It owns the assistant UI, settings form, chat transcript, approval preview, quick actions, and recent audit display.

`TallyPrimeAiAssistant.Core`

Pure application logic. It includes:

- Domain models for settings, ledgers, vouchers, plans, and audit records.
- `TallyXmlBuilder` for generating XML envelopes.
- `TallyXmlParser` for import responses and common collections.
- `TallyHttpClient` for HTTP POST requests to TallyPrime.
- `RuleBasedCommandPlanner` for offline natural-language command mapping.
- `OpenAiCompatibleCommandPlanner` for optional cloud planning.
- `ToolExecutor` for approval enforcement, Tally calls, and audit logging.

## Write Flow

1. User asks for a write operation.
2. Planner creates an `AssistantPlan`.
3. UI renders pending fields and editable voucher lines.
4. User approves.
5. `ToolExecutor` checks company, approval state, and voucher balance.
6. XML is generated and sent to TallyPrime.
7. Tally response is parsed.
8. Audit entry is appended.

## Read Flow

1. User asks for a report or list.
2. Planner selects a read-only tool.
3. Executor sends XML to TallyPrime.
4. Response is summarized in the chat transcript.
5. Audit entry is appended.

## Extending The Assistant

Add new capabilities by introducing a typed tool rather than letting the model send arbitrary XML. A typical addition should include:

- New model type if needed.
- XML builder method.
- Parser method if response needs normalization.
- Planner mapping.
- Executor branch.
- Focused tests.
- UI preview fields for write actions.

Good next tools:

- `CreateStockItem`
- `CreateInventorySalesInvoice`
- `DuplicateVoucherCheck`
- Full inventory allocation voucher import
- Voucher-level bank matching against exported Tally day book
- OCR table learning for vendor-specific invoice layouts
