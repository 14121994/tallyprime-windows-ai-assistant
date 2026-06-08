import { mkdir, writeFile } from "node:fs/promises";
import path from "node:path";

const outDir = path.resolve("docs/ui-previews");
const width = 1440;
const height = 1440;

const colors = {
  page: "#F5F6F2",
  panel: "#FFFFFF",
  line: "#D8DDD2",
  muted: "#526057",
  text: "#1F2722",
  teal: "#216869",
  tealSoft: "#E4F0ED",
  green: "#2E7D50",
  red: "#9E3D32",
  amber: "#B87503",
  blue: "#2D5D7B",
  goldSoft: "#FFF7E2",
  redSoft: "#FCEBE8",
  blueSoft: "#E7F0F5"
};

function esc(value) {
  return String(value ?? "")
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;");
}

function svg(parts) {
  return `<?xml version="1.0" encoding="UTF-8"?>
<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="0 0 ${width} ${height}" role="img">
  <title>TallyPrime AI Assistant UI preview</title>
  <style>
    text { font-family: "Segoe UI", Arial, sans-serif; fill: ${colors.text}; }
    .muted { fill: ${colors.muted}; }
    .title { font-size: 25px; font-weight: 700; }
    .subtitle { font-size: 13px; }
    .h2 { font-size: 17px; font-weight: 700; }
    .h3 { font-size: 14px; font-weight: 700; }
    .label { font-size: 12px; fill: ${colors.muted}; }
    .body { font-size: 13px; }
    .small { font-size: 11px; fill: ${colors.muted}; }
    .buttonText { font-size: 13px; font-weight: 600; fill: white; }
    .buttonTextSecondary { font-size: 13px; font-weight: 600; fill: ${colors.teal}; }
    .tableHead { font-size: 12px; fill: ${colors.muted}; font-weight: 700; }
    .mono { font-family: Consolas, Menlo, monospace; font-size: 12px; }
  </style>
  <rect width="${width}" height="${height}" fill="${colors.page}" />
  ${parts.join("\n")}
</svg>`;
}

function rect(x, y, w, h, fill = colors.panel, stroke = colors.line, r = 8, extra = "") {
  return `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${fill}" stroke="${stroke}" ${extra}/>`;
}

function text(x, y, value, cls = "body", anchor = "start") {
  return `<text x="${x}" y="${y}" class="${cls}" text-anchor="${anchor}">${esc(value)}</text>`;
}

function pill(x, y, label, fill, stroke = fill, textColor = "white", w = null) {
  const widthGuess = w ?? Math.max(74, label.length * 7 + 24);
  const cls = textColor === "white" ? "buttonText" : "buttonTextSecondary";
  return [
    rect(x, y, widthGuess, 30, fill, stroke, 5),
    `<text x="${x + widthGuess / 2}" y="${y + 20}" class="${cls}" text-anchor="middle">${esc(label)}</text>`
  ].join("\n");
}

function field(x, y, label, value, w = 212) {
  return [
    text(x, y, label, "label"),
    rect(x, y + 8, w, 34, "#FFFFFF", "#BFC9BB", 3),
    text(x + 10, y + 31, value, "body")
  ].join("\n");
}

function checkbox(x, y, label, checked = true) {
  return [
    rect(x, y - 12, 14, 14, "#FFFFFF", "#8FB5AA", 2),
    checked ? `<path d="M${x + 3} ${y - 5} L${x + 6} ${y - 1} L${x + 12} ${y - 10}" stroke="${colors.teal}" stroke-width="2" fill="none"/>` : "",
    text(x + 22, y, label, "body")
  ].join("\n");
}

function sectionHeader(x, y, title, subtitle = "") {
  return [
    text(x, y, title, "h2"),
    subtitle ? text(x, y + 21, subtitle, "subtitle muted") : ""
  ].join("\n");
}

function appFrame(activeTab) {
  const parts = [];
  parts.push(text(22, 38, "TallyPrime AI Assistant", "title"));
  parts.push(text(22, 60, "Local accounting copilot for TallyPrime XML/HTTP workflows", "subtitle muted"));
  parts.push(`<circle cx="1292" cy="43" r="6" fill="${colors.green}"/>`);
  parts.push(text(1306, 48, "Connected", "subtitle muted"));

  parts.push(rect(18, 80, 280, 800));
  parts.push(text(34, 112, "Connection", "h2"));
  parts.push(field(34, 132, "Host", "localhost", 230));
  parts.push(field(34, 186, "Port", "9000", 230));
  parts.push(field(34, 240, "Company", "Demo Company", 230));
  parts.push(checkbox(34, 310, "Require approval for writes"));
  parts.push(pill(34, 329, "Check Connection", colors.teal, colors.teal, "white", 230));
  parts.push(pill(34, 365, "Save Settings", "#FFFFFF", "#8FB5AA", colors.teal, 230));
  parts.push(line(34, 421, 264, 421));
  parts.push(text(34, 452, "Quick Actions", "h2"));
  ["List companies", "List ledgers", "Show trial balance", "Show outstanding", "Show inventory"].forEach((label, index) => {
    parts.push(pill(34, 468 + index * 36, label, "#FFFFFF", "#8FB5AA", colors.teal, 230));
  });
  parts.push(line(34, 674, 264, 674));
  parts.push(text(34, 705, "OCR Tools", "h2"));
  parts.push(field(34, 725, "Tesseract Path", "tesseract", 230));
  parts.push(field(34, 779, "Poppler Path", "pdftoppm", 230));
  parts.push(field(34, 833, "OCR Language", "eng", 230));

  parts.push(rect(1160, 80, 260, 800));
  parts.push(text(1176, 112, "Recent Audit", "h2"));
  [
    ["08 May 09:43", "Create Purchase voucher", "Success"],
    ["08 May 09:38", "OCR invoice extract", "Success"],
    ["08 May 09:31", "Bank CSV import", "Success"],
    ["08 May 09:18", "Inventory refresh", "Success"],
    ["08 May 09:12", "Export TDL files", "Success"]
  ].forEach((row, index) => {
    const y = 144 + index * 82;
    parts.push(line(1176, y + 52, 1404, y + 52));
    parts.push(text(1176, y, row[0], "small"));
    parts.push(text(1386, y, row[2], "small", "end"));
    parts.push(text(1176, y + 24, row[1], "body"));
  });

  parts.push(tabBar(318, 80, activeTab));
  return parts;
}

function line(x1, y1, x2, y2, stroke = colors.line) {
  return `<line x1="${x1}" y1="${y1}" x2="${x2}" y2="${y2}" stroke="${stroke}" />`;
}

function tabBar(x, y, active) {
  const tabs = ["Assistant", "Invoice OCR", "Bank", "Inventory", "TDL"];
  let offset = x;
  const parts = [];
  tabs.forEach((tab) => {
    const w = tab === "Invoice OCR" ? 116 : 96;
    const selected = tab === active;
    parts.push(rect(offset, y, w, 36, selected ? colors.panel : "#EEF1EA", colors.line, 6));
    parts.push(text(offset + w / 2, y + 23, tab, selected ? "h3" : "body", "middle"));
    offset += w + 6;
  });
  return parts.join("\n");
}

function table(x, y, widths, headers, rows, rowH = 34) {
  const total = widths.reduce((a, b) => a + b, 0);
  const parts = [rect(x, y, total, rowH * (rows.length + 1), "#FFFFFF", colors.line, 5)];
  let currentX = x;
  headers.forEach((header, i) => {
    parts.push(rect(currentX, y, widths[i], rowH, "#F1F4ED", colors.line, 0));
    parts.push(text(currentX + 10, y + 22, header, "tableHead"));
    currentX += widths[i];
  });
  rows.forEach((row, r) => {
    currentX = x;
    const rowY = y + rowH * (r + 1);
    row.forEach((cell, c) => {
      parts.push(rect(currentX, rowY, widths[c], rowH, "#FFFFFF", colors.line, 0));
      parts.push(text(currentX + 10, rowY + 22, cell, "body"));
      currentX += widths[c];
    });
  });
  return parts.join("\n");
}

function chatPreview() {
  const parts = appFrame("Assistant");
  parts.push(rect(318, 126, 822, 492));
  parts.push(chatBubble(338, 150, 480, "Assistant", "Ready. Connect to TallyPrime, set the company, then ask for reports or draft accounting actions.", false));
  parts.push(chatBubble(638, 240, 480, "You", "Create a sales invoice for ABC Traders for 10 laptops at Rs 45000 each", true));
  parts.push(chatBubble(338, 330, 620, "Assistant", "Sales voucher drafted for ABC Traders. Review the pending action before approving it.", false));

  parts.push(approvalPanel(318, 638, "Draft Sales voucher", [
    ["Action", "CreateVoucher"],
    ["Company", "Demo Company"],
    ["Voucher Type", "Sales"],
    ["Party", "ABC Traders"],
    ["Debit Total", "450000.00"],
    ["Credit Total", "450000.00"]
  ], [
    ["ABC Traders", "Yes", "450000.00"],
    ["Sales Accounts", "No", "450000.00"]
  ]));
  parts.push(rect(318, 826, 822, 54));
  parts.push(text(334, 858, "Ask TallyPrime AI Assistant...", "muted"));
  parts.push(pill(1038, 838, "Send", colors.teal, colors.teal, "white", 82));
  return svg(parts);
}

function chatBubble(x, y, w, sender, message, user) {
  return [
    rect(x, y, w, 72, user ? colors.tealSoft : "#FFFFFF", user ? "#A5C8BF" : colors.line),
    text(x + 14, y + 24, sender, "h3"),
    text(x + 14, y + 50, message, "body")
  ].join("\n");
}

function approvalPanel(x, y, title, fields, lines) {
  const parts = [rect(x, y, 822, 170), text(x + 16, y + 29, title, "h2"), text(x + 16, y + 51, "Review the pending action before approving it.", "subtitle muted")];
  parts.push(pill(x + 610, y + 16, "Approve", colors.teal, colors.teal, "white", 86));
  parts.push(pill(x + 704, y + 16, "Reject", colors.red, colors.red, "white", 82));
  parts.push(table(x + 16, y + 66, [140, 250, 120, 120], ["Field", "Value", "Field", "Value"], [
    [fields[0]?.[0] ?? "", fields[0]?.[1] ?? "", fields[1]?.[0] ?? "", fields[1]?.[1] ?? ""],
    [fields[2]?.[0] ?? "", fields[2]?.[1] ?? "", fields[3]?.[0] ?? "", fields[3]?.[1] ?? ""]
  ], 28));
  parts.push(table(x + 16, y + 136, [250, 80, 130], ["Ledger", "Debit", "Amount"], lines, 28));
  return parts.join("\n");
}

function invoicePreview() {
  const parts = appFrame("Invoice OCR");
  parts.push(rect(318, 126, 822, 754));
  parts.push(sectionHeader(338, 158, "OCR Invoice Entry", "Extract, review GST, map ledgers/items, then create a voucher draft."));
  parts.push(pill(338, 184, "Upload PDF or Image", colors.teal, colors.teal, "white", 165));
  parts.push(pill(804, 142, "Purchase Draft", colors.teal, colors.teal, "white", 120));
  parts.push(pill(934, 142, "Sales Draft", colors.teal, colors.teal, "white", 100));
  parts.push(pill(1044, 142, "Register", "#FFFFFF", "#8FB5AA", colors.teal, 80));

  parts.push(field(338, 236, "Party", "ABC Traders Pvt Ltd", 240));
  parts.push(field(596, 236, "GSTIN", "29ABCDE1234F1Z5", 220));
  parts.push(field(834, 236, "Invoice No", "INV-1001", 220));
  parts.push(field(338, 300, "Taxable", "450000.00", 160));
  parts.push(field(516, 300, "CGST", "40500.00", 150));
  parts.push(field(684, 300, "SGST", "40500.00", 150));
  parts.push(field(852, 300, "Invoice Total", "531000.00", 202));
  parts.push(text(338, 380, "Duplicate check: no duplicate invoice found.", "body"));

  parts.push(table(338, 410, [215, 70, 100, 145, 145], ["Item", "HSN", "Taxable", "Ledger", "Stock Item"], [
    ["Laptop", "847130", "450000.00", "Purchase Accounts", "Laptop"]
  ], 36));
  parts.push(table(338, 506, [90, 560], ["Severity", "GST Check"], [
    ["Info", "GSTIN format looks valid."],
    ["Info", "GST breakup reconciles with invoice total."],
    ["Warning", "Review HSN/SAC for any low-confidence OCR item rows."]
  ], 36));
  parts.push(table(338, 650, [95, 280, 70], ["Field", "Value", "Conf."], [
    ["Party", "ABC Traders Pvt Ltd", "0.82"],
    ["GSTIN", "29ABCDE1234F1Z5", "0.88"],
    ["Total", "531000.00", "0.86"]
  ], 32));
  parts.push(rect(806, 650, 314, 178, "#FBFCFA", colors.line, 6));
  parts.push(text(824, 680, "Raw OCR Text", "h3"));
  [
    "Supplier: ABC Traders Pvt Ltd",
    "GSTIN: 29ABCDE1234F1Z5",
    "Invoice No: INV-1001",
    "Laptop 847130 10 45000 450000",
    "CGST 40500 SGST 40500 Total 531000"
  ].forEach((lineText, index) => parts.push(text(824, 708 + index * 22, lineText, "mono")));
  return svg(parts);
}

function bankPreview() {
  const parts = appFrame("Bank");
  parts.push(rect(318, 126, 822, 754));
  parts.push(sectionHeader(338, 158, "Bank Reconciliation", "Import bank CSV, match with Tally Day Book, and create reviewed voucher drafts."));
  parts.push(pill(338, 190, "Import Bank CSV", colors.teal, colors.teal, "white", 140));
  parts.push(pill(966, 142, "Create Voucher Draft", colors.teal, colors.teal, "white", 154));
  parts.push(table(338, 244, [88, 220, 86, 86, 92, 130, 92], ["Date", "Description", "Debit", "Credit", "Status", "Ledger", "Voucher"], [
    ["05/05/26", "Rent payment UTR123", "10000", "", "Matched", "Rent", "Payment"],
    ["06/05/26", "Customer receipt", "", "25000", "Suggested", "Suspense Receipts", "Receipt"],
    ["07/05/26", "Bank charges", "450", "", "Suggested", "Bank Charges", "Payment"],
    ["07/05/26", "GST payment", "18000", "", "Suggested", "GST Payable", "Payment"]
  ], 42));
  parts.push(table(338, 468, [100, 640], ["Severity", "Message"], [
    ["Info", "Loaded 4 bank entries. Matched 1; suggested 2 payments and 1 receipts."],
    ["Warning", "Possible duplicate statement entries will be flagged by date, reference, amount, and narration."]
  ], 42));
  parts.push(approvalPanel(338, 626, "Create Payment voucher from bank statement", [
    ["Action", "CreateVoucher"],
    ["Company", "Demo Company"],
    ["Date", "2026-05-07"],
    ["Amount", "450.00"]
  ], [
    ["Bank Charges", "Yes", "450.00"],
    ["Bank Accounts", "No", "450.00"]
  ]));
  return svg(parts);
}

function inventoryPreview() {
  const parts = appFrame("Inventory");
  parts.push(rect(318, 126, 822, 754));
  parts.push(sectionHeader(338, 158, "Inventory Intelligence", "Read stock items from TallyPrime and flag stock or valuation risks."));
  parts.push(pill(1036, 142, "Refresh", colors.teal, colors.teal, "white", 84));
  parts.push(table(338, 220, [92, 180, 170, 300], ["Severity", "Item", "Metric", "Recommendation"], [
    ["Warning", "Laptop", "Qty 2, reorder 5", "Prepare purchase suggestion or verify pending purchase orders."],
    ["Error", "Printer Toner", "Closing quantity -3", "Review stock journal, sales entry, or physical stock mismatch."],
    ["Warning", "Router", "Zero qty, value 24000", "Review valuation or stock adjustment entries."],
    ["Info", "All items", "138 items reviewed", "No issue found for remaining stock items."]
  ], 46));
  parts.push(table(338, 494, [210, 150, 90, 110, 100], ["Item", "Group", "Qty", "Value", "Reorder"], [
    ["Laptop", "Electronics", "2", "90000.00", "5"],
    ["Printer Toner", "Consumables", "-3", "-4500.00", "10"],
    ["Router", "Networking", "0", "24000.00", "2"],
    ["USB Cable", "Accessories", "120", "18000.00", "25"]
  ], 40));
  return svg(parts);
}

function tdlPreview() {
  const parts = appFrame("TDL");
  parts.push(rect(318, 126, 822, 754));
  parts.push(sectionHeader(338, 158, "Custom TDL Extensions", "Export helper TDL collections for richer ledger, stock, and voucher access."));
  parts.push(pill(338, 190, "Export TDL Files", colors.teal, colors.teal, "white", 140));
  parts.push(rect(338, 254, 760, 332, "#FBFCFA", colors.line, 6));
  parts.push(text(358, 288, "Exported TDL files:", "h3"));
  [
    "%APPDATA%\\TallyPrimeAiAssistant\\tdl\\ai-assistant-ledger-export.tdl",
    "%APPDATA%\\TallyPrimeAiAssistant\\tdl\\ai-assistant-stock-export.tdl",
    "%APPDATA%\\TallyPrimeAiAssistant\\tdl\\ai-assistant-voucher-export.tdl"
  ].forEach((lineText, index) => parts.push(text(358, 324 + index * 28, lineText, "mono")));
  parts.push(rect(358, 424, 700, 116, colors.blueSoft, "#B8CDD9", 6));
  parts.push(text(378, 456, "[Collection: AIAssistantStockItems]", "mono"));
  parts.push(text(378, 482, "Type  : Stock Item", "mono"));
  parts.push(text(378, 508, "Fetch : Name, Parent, BaseUnits, ClosingBalance, ClosingValue, ReorderDetails", "mono"));
  return svg(parts);
}

function settingsPreview() {
  const parts = appFrame("Assistant");
  parts.push(rect(318, 126, 822, 754));
  parts.push(sectionHeader(338, 158, "Settings And Tool Defaults", "Connection, OCR, planner, and ledger defaults used across assistant workflows."));
  parts.push(table(338, 214, [220, 480], ["Setting", "Current value"], [
    ["Tally endpoint", "http://localhost:9000"],
    ["Default company", "Demo Company"],
    ["OCR engine", "Tesseract CLI"],
    ["PDF renderer", "Poppler pdftoppm"],
    ["Default bank ledger", "Bank Accounts"],
    ["Default sales ledger", "Sales Accounts"],
    ["Default purchase ledger", "Purchase Accounts"],
    ["Write safety", "Approval required before every Tally import"]
  ], 42));
  parts.push(rect(338, 608, 700, 104, colors.goldSoft, "#E4C56A", 6));
  parts.push(text(358, 640, "Operational note", "h3"));
  parts.push(text(358, 670, "TallyPrime must be running and the target company must be loaded before report, voucher, or inventory actions.", "body"));
  return svg(parts);
}

async function main() {
  await mkdir(outDir, { recursive: true });
  const screens = [
    ["assistant-chat.svg", "Assistant Chat And Voucher Approval", chatPreview()],
    ["invoice-ocr.svg", "Invoice OCR Review", invoicePreview()],
    ["bank-reconciliation.svg", "Bank Reconciliation", bankPreview()],
    ["inventory-intelligence.svg", "Inventory Intelligence", inventoryPreview()],
    ["tdl-export.svg", "Custom TDL Export", tdlPreview()],
    ["settings-overview.svg", "Settings Overview", settingsPreview()]
  ];

  for (const [fileName, , content] of screens) {
    await writeFile(path.join(outDir, fileName), content, "utf8");
  }

  const index = `<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1" />
  <title>TallyPrime AI Assistant UI Previews</title>
  <style>
    body { margin: 0; background: ${colors.page}; color: ${colors.text}; font-family: "Segoe UI", Arial, sans-serif; }
    main { max-width: 1220px; margin: 32px auto; padding: 0 20px; }
    h1 { margin: 0 0 6px; font-size: 28px; }
    p { color: ${colors.muted}; margin: 0 0 24px; }
    section { margin: 0 0 32px; background: white; border: 1px solid ${colors.line}; border-radius: 8px; padding: 16px; }
    h2 { font-size: 18px; margin: 0 0 12px; }
    img { width: 100%; height: auto; border: 1px solid ${colors.line}; border-radius: 8px; display: block; }
  </style>
</head>
<body>
  <main>
    <h1>TallyPrime AI Assistant UI Previews</h1>
    <p>Static preview renders generated from the current WPF feature set.</p>
    ${screens.map(([fileName, title]) => `<section><h2>${esc(title)}</h2><img src="./${fileName}" alt="${esc(title)}" /></section>`).join("\n    ")}
  </main>
</body>
</html>`;
  await writeFile(path.join(outDir, "index.html"), index, "utf8");

  console.log(`Generated ${screens.length} previews in ${outDir}`);
}

await main();
