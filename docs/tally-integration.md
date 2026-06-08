# TallyPrime Integration Notes

## Local Endpoint

The app posts XML envelopes to the configured TallyPrime endpoint. The default is:

```text
http://localhost:9000
```

The user must keep TallyPrime running and load the target company before sending company-specific requests.

## Health Check

The health check uses a company collection export request. If TallyPrime responds, the app marks the connection as reachable and shows the returned company names.

## Collection Export

The app uses collection exports for data such as companies and ledgers.

```xml
<ENVELOPE>
  <HEADER>
    <VERSION>1</VERSION>
    <TALLYREQUEST>Export</TALLYREQUEST>
    <TYPE>Collection</TYPE>
    <ID>AI Assistant Ledgers</ID>
  </HEADER>
  <BODY>
    <DESC>
      <STATICVARIABLES>
        <SVEXPORTFORMAT>$$SysName:XML</SVEXPORTFORMAT>
        <SVCURRENTCOMPANY>Demo Company</SVCURRENTCOMPANY>
      </STATICVARIABLES>
      <TDL>
        <TDLMESSAGE>
          <COLLECTION NAME="AI Assistant Ledgers" ISMODIFY="No">
            <TYPE>Ledger</TYPE>
            <FETCH>Name,Parent,ClosingBalance</FETCH>
          </COLLECTION>
        </TDLMESSAGE>
      </TDL>
    </DESC>
  </BODY>
</ENVELOPE>
```

## Report Export

Report export uses `TALLYREQUEST` = `Export Data`, `TYPE` = `Data`, and `ID` = the report name.

Supported MVP report names:

- `Trial Balance`
- `Balance Sheet`
- `Profit and Loss`
- `Bills Receivable`
- `Bills Payable`
- `Sales Register`
- `Purchase Register`
- `Cash Book`
- `Day Book`

## Ledger Import

Ledger creation targets `REPORTNAME` = `All Masters`.

## Voucher Import

Voucher creation targets `REPORTNAME` = `Vouchers`.

Debit lines are generated with:

```xml
<ISDEEMEDPOSITIVE>Yes</ISDEEMEDPOSITIVE>
<AMOUNT>-1000.00</AMOUNT>
```

Credit lines are generated with:

```xml
<ISDEEMEDPOSITIVE>No</ISDEEMEDPOSITIVE>
<AMOUNT>1000.00</AMOUNT>
```

## Phase Two Integration Work

Implemented phase-two integration surfaces now include:

- Stock item collection export for inventory intelligence.
- OCR invoice conversion into accounting voucher drafts.
- Bank statement CSV conversion into payment/receipt voucher drafts.
- Helper TDL template export.

Production hardening should still add:

- Duplicate voucher checks before import.
- Master existence validation before import.
- Inventory invoice XML with item allocations.
- Voucher-level bank matching against exported Tally vouchers/day book.
- Loaded TDL validation hooks inside TallyPrime.
