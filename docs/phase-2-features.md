# Phase 2 Features

## OCR Invoice Entry

The app now includes an **Invoice OCR** tab. It accepts PDF, image, and text files. OCR is implemented through local command-line tools:

- Tesseract for image OCR.
- Poppler `pdftoppm` for rendering PDF pages before OCR.

Both paths are configurable in the left settings panel. The defaults are `tesseract` and `pdftoppm`, which work when those tools are available in the Windows `PATH`.

The OCR workflow extracts:

- Supplier/customer name
- GSTIN
- Invoice number
- Invoice date
- Line items
- HSN/SAC when detected
- Taxable amount
- CGST, SGST, IGST
- Invoice total
- OCR and parse confidence

After review, the user can create either a Purchase voucher draft or a Sales voucher draft. The existing approval panel is reused before posting to TallyPrime.

## Duplicate Invoice Detection

The duplicate registry is stored at:

```text
%APPDATA%\TallyPrimeAiAssistant\duplicate-invoices.json
```

The duplicate key uses party GSTIN/name, invoice number, invoice date, and total amount. Successful OCR voucher approvals automatically register the invoice key.

## Ledger And Item Mapping

Mappings are stored at:

```text
%APPDATA%\TallyPrimeAiAssistant\ledger-item-mappings.json
```

The OCR review grid shows mapped ledger and stock item columns. These are editable before voucher conversion.

## GST Checks

The GST checker validates:

- GSTIN format
- Missing invoice number
- Missing invoice date
- CGST/SGST mismatch
- IGST mixed with CGST/SGST
- Taxable + GST versus invoice total
- Missing HSN/SAC on detected item lines

GST errors and warnings appear in the OCR review screen before voucher creation.

## Bank Reconciliation

The **Bank** tab imports bank statement CSV files. It supports common columns such as:

- Date
- Description/Narration/Particulars
- Reference/UTR/Cheque No
- Debit/Withdrawal
- Credit/Deposit
- Amount
- Balance

When a default company is configured, the assistant also tries to export the TallyPrime Day Book and match bank rows by date and amount. Unmatched rows are classified as Payment or Receipt suggestions, with guessed counterparty ledgers for common descriptions such as rent, salary, GST, interest, and bank charges.

## Inventory Intelligence

The **Inventory** tab reads stock items from TallyPrime and flags:

- Negative stock
- Stock at or below reorder level
- Zero quantity with non-zero value

This uses the TallyPrime stock item collection export.

## Custom TDL Extensions

The **TDL** tab exports helper TDL files to:

```text
%APPDATA%\TallyPrimeAiAssistant\tdl
```

Generated templates include ledger, stock item, and voucher collections for richer future integrations.
