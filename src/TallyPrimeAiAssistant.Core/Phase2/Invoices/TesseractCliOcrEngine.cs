using System.Diagnostics;
using System.Globalization;
using System.Text;
using TallyPrimeAiAssistant.Core.Models;

namespace TallyPrimeAiAssistant.Core.Phase2.Invoices;

public sealed class TesseractCliOcrEngine : IInvoiceOcrEngine
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".bmp", ".tif", ".tiff", ".webp"
    };

    public async Task<OcrExtractionResult> ExtractAsync(string sourcePath, AssistantSettings settings, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(sourcePath))
        {
            return Failure(sourcePath, "The selected invoice file does not exist.");
        }

        var extension = Path.GetExtension(sourcePath);
        if (ImageExtensions.Contains(extension))
        {
            return await ExtractImageAsync(sourcePath, settings, cancellationToken);
        }

        if (extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return await ExtractPdfAsync(sourcePath, settings, cancellationToken);
        }

        if (extension.Equals(".txt", StringComparison.OrdinalIgnoreCase))
        {
            var text = await File.ReadAllTextAsync(sourcePath, cancellationToken);
            return new OcrExtractionResult
            {
                SourcePath = sourcePath,
                EngineName = "Plain text",
                RawText = text,
                MeanConfidence = string.IsNullOrWhiteSpace(text) ? 0 : 1,
                Success = !string.IsNullOrWhiteSpace(text)
            };
        }

        return Failure(sourcePath, $"Unsupported invoice file type: {extension}");
    }

    private async Task<OcrExtractionResult> ExtractPdfAsync(string sourcePath, AssistantSettings settings, CancellationToken cancellationToken)
    {
        var workDirectory = Path.Combine(Path.GetTempPath(), "TallyPrimeAiAssistant", "ocr", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workDirectory);

        try
        {
            var outputPrefix = Path.Combine(workDirectory, "page");
            var render = await RunProcessAsync(settings.Ocr.PopplerPdftoppmPath,
                [
                    "-png",
                    "-r",
                    Math.Max(100, settings.Ocr.PdfRenderDpi).ToString(CultureInfo.InvariantCulture),
                    sourcePath,
                    outputPrefix
                ],
                cancellationToken);

            if (render.ExitCode != 0)
            {
                return Failure(sourcePath, "PDF rendering failed. Configure Poppler pdftoppm path in settings. " + render.ErrorText);
            }

            var images = Directory.GetFiles(workDirectory, "page-*.png")
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (images.Count == 0)
            {
                return Failure(sourcePath, "PDF rendering completed but produced no page images.");
            }

            var text = new StringBuilder();
            var confidence = 0m;
            var confidenceCount = 0;

            foreach (var image in images)
            {
                var page = await ExtractImageAsync(image, settings, cancellationToken);
                text.AppendLine(page.RawText);
                if (page.MeanConfidence > 0)
                {
                    confidence += page.MeanConfidence;
                    confidenceCount++;
                }
            }

            return new OcrExtractionResult
            {
                SourcePath = sourcePath,
                EngineName = "Tesseract + Poppler",
                RawText = text.ToString(),
                MeanConfidence = confidenceCount == 0 ? 0 : confidence / confidenceCount,
                Success = text.Length > 0
            };
        }
        finally
        {
            TryDeleteDirectory(workDirectory);
        }
    }

    private async Task<OcrExtractionResult> ExtractImageAsync(string sourcePath, AssistantSettings settings, CancellationToken cancellationToken)
    {
        var result = await RunProcessAsync(settings.Ocr.TesseractPath,
            [
                sourcePath,
                "stdout",
                "-l",
                string.IsNullOrWhiteSpace(settings.Ocr.Language) ? "eng" : settings.Ocr.Language,
                "--psm",
                "6",
                "tsv"
            ],
            cancellationToken);

        if (result.ExitCode != 0)
        {
            return Failure(sourcePath, "OCR failed. Configure Tesseract path in settings. " + result.ErrorText);
        }

        var (text, confidence) = ParseTsv(result.OutputText);
        return new OcrExtractionResult
        {
            SourcePath = sourcePath,
            EngineName = "Tesseract",
            RawText = text,
            MeanConfidence = confidence,
            Success = !string.IsNullOrWhiteSpace(text)
        };
    }

    private static (string Text, decimal Confidence) ParseTsv(string tsv)
    {
        var lines = tsv.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length <= 1)
        {
            return (tsv, string.IsNullOrWhiteSpace(tsv) ? 0 : 0.50m);
        }

        var linesByKey = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var confidenceTotal = 0m;
        var confidenceCount = 0;

        foreach (var line in lines.Skip(1))
        {
            var columns = line.Split('\t');
            if (columns.Length < 12)
            {
                continue;
            }

            var word = columns[11].Trim();
            if (string.IsNullOrWhiteSpace(word))
            {
                continue;
            }

            var key = string.Join(':', columns[1], columns[2], columns[3], columns[4]);
            if (!linesByKey.TryGetValue(key, out var words))
            {
                words = [];
                linesByKey[key] = words;
            }

            words.Add(word);
            if (decimal.TryParse(columns[10], NumberStyles.Number, CultureInfo.InvariantCulture, out var confidence) && confidence >= 0)
            {
                confidenceTotal += confidence / 100m;
                confidenceCount++;
            }
        }

        var text = string.Join(Environment.NewLine, linesByKey.Values.Select(words => string.Join(' ', words)));
        return (text, confidenceCount == 0 ? 0 : confidenceTotal / confidenceCount);
    }

    private static async Task<ProcessResult> RunProcessAsync(string fileName, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        try
        {
            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return new ProcessResult(1, string.Empty, "Could not start OCR process.");
            }

            var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            return new ProcessResult(process.ExitCode, await outputTask, await errorTask);
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return new ProcessResult(1, string.Empty, exception.Message);
        }
    }

    private static OcrExtractionResult Failure(string sourcePath, string message)
    {
        return new OcrExtractionResult
        {
            SourcePath = sourcePath,
            EngineName = "Tesseract",
            Success = false,
            Error = message
        };
    }

    private static void TryDeleteDirectory(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch
        {
            // Temporary OCR artifacts can be cleaned up by the OS if deletion is blocked.
        }
    }

    private sealed record ProcessResult(int ExitCode, string OutputText, string ErrorText);
}
