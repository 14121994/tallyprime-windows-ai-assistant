using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace TallyPrimeAiAssistant.Core.Phase2.Invoices;

public sealed class DuplicateInvoiceService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly string _path;

    public DuplicateInvoiceService(string path)
    {
        _path = path;
    }

    public async Task MarkDuplicateAsync(InvoiceOcrResult invoice, CancellationToken cancellationToken = default)
    {
        var records = await ReadAllAsync(cancellationToken);
        var key = BuildKey(invoice);
        invoice.DuplicateKey = key;

        var existing = records.FirstOrDefault(record => record.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
        {
            invoice.IsDuplicate = false;
            invoice.DuplicateMessage = string.Empty;
            return;
        }

        invoice.IsDuplicate = true;
        invoice.DuplicateMessage = $"Possible duplicate of invoice {existing.InvoiceNumber} imported on {existing.CreatedAt.LocalDateTime:dd MMM yyyy}.";
    }

    public async Task RegisterAsync(InvoiceOcrResult invoice, CancellationToken cancellationToken = default)
    {
        var records = await ReadAllAsync(cancellationToken);
        var key = BuildKey(invoice);
        invoice.DuplicateKey = key;

        if (records.Any(record => record.Key.Equals(key, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        records.Add(new DuplicateInvoiceRecord
        {
            Key = key,
            PartyName = invoice.PartyName,
            PartyGstin = invoice.PartyGstin,
            InvoiceNumber = invoice.InvoiceNumber,
            InvoiceDate = invoice.InvoiceDate,
            TotalAmount = invoice.TotalAmount,
            SourcePath = invoice.SourcePath
        });

        await WriteAllAsync(records, cancellationToken);
    }

    public static string BuildKey(InvoiceOcrResult invoice)
    {
        var raw = string.Join('|',
            Normalize(invoice.PartyGstin),
            Normalize(invoice.PartyName),
            Normalize(invoice.InvoiceNumber),
            invoice.InvoiceDate?.ToString("yyyyMMdd", CultureInfo.InvariantCulture) ?? string.Empty,
            invoice.TotalAmount.ToString("0.00", CultureInfo.InvariantCulture));

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes);
    }

    private async Task<List<DuplicateInvoiceRecord>> ReadAllAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_path))
        {
            return [];
        }

        await using var stream = File.OpenRead(_path);
        return await JsonSerializer.DeserializeAsync<List<DuplicateInvoiceRecord>>(stream, SerializerOptions, cancellationToken)
               ?? [];
    }

    private async Task WriteAllAsync(List<DuplicateInvoiceRecord> records, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var stream = File.Create(_path);
        await JsonSerializer.SerializeAsync(stream, records, SerializerOptions, cancellationToken);
    }

    private static string Normalize(string value)
    {
        return value.Trim().ToUpperInvariant();
    }
}
