using FinTrack.Application.Categorization;
using FinTrack.Application.Accounts;
using FinTrack.Application.Categories;
using FinTrack.Application.Common;
using FinTrack.Application.Transactions;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace FinTrack.Application.Imports;

public sealed class ImportService : IImportService
{
    private const char ByteOrderMark = (char)0xFEFF;
    private const string AlreadyImportedError = "Este lançamento já foi importado.";

    private static readonly string NonBreakingSpace = ((char)0x00A0).ToString();

    private static readonly string[] RequiredColumns =
    {
        "description",
        "amount",
        "date"
    };
    private static readonly Dictionary<string, string[]> ColumnAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["description"] = new[] { "description", "title", "descricao", "descrição", "historico", "histórico", "name", "nome" },
        ["amount"] = new[] { "amount", "valor", "value", "total" },
        ["type"] = new[] { "type", "tipo" },
        ["date"] = new[] { "date", "data", "postedAt", "posted_at" },
        ["accountId"] = new[] { "accountId", "account_id", "contaId", "conta_id" },
        ["categoryId"] = new[] { "categoryId", "category_id", "categoriaId", "categoria_id" },
        ["dueDate"] = new[] { "dueDate", "due_date", "vencimento" },
        ["isPaid"] = new[] { "isPaid", "is_paid", "pago" },
        ["paymentDate"] = new[] { "paymentDate", "payment_date", "dataPagamento", "data_pagamento" }
    };
    private static readonly Regex CardStatementLineRegex = new(
        @"^(?<date>\d{4}-\d{2}-\d{2}|\d{1,2}[\/.-]\d{1,2}(?:[\/.-]\d{2,4})?)\s+(?<description>.+?)\s+(?<amount>-?(?:R\$\s*)?(?:\d{1,3}(?:\.\d{3})+|\d+)(?:,\d{2})|-?(?:R\$\s*)?\d+(?:\.\d{2})?)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly IImportBatchRepository _importBatchRepository;
    private readonly ITransactionRepository _transactionRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ICategoryKeywordRuleRepository _categoryKeywordRuleRepository;

    public ImportService(
        IImportBatchRepository importBatchRepository,
        ITransactionRepository transactionRepository,
        IAccountRepository accountRepository,
        ICategoryRepository categoryRepository,
        ICategoryKeywordRuleRepository categoryKeywordRuleRepository)
    {
        _importBatchRepository = importBatchRepository;
        _transactionRepository = transactionRepository;
        _accountRepository = accountRepository;
        _categoryRepository = categoryRepository;
        _categoryKeywordRuleRepository = categoryKeywordRuleRepository;
    }

    public async Task<CsvImportPreviewDto> PreviewCsvAsync(
        Guid userId,
        CsvPreviewRequest request,
        CancellationToken cancellationToken)
    {
        var rows = await ParseAndValidateAsync(
            userId,
            ParseCsv(request.Content),
            new ImportDefaults(request.DefaultAccountId, request.DefaultCategoryId, request.AmountMode),
            cancellationToken);
        return BuildPreview(rows);
    }

    public async Task<Result<ImportBatchDto>> CommitCsvAsync(
        Guid userId,
        CommitCsvImportRequest request,
        CancellationToken cancellationToken)
    {
        var contentHash = ComputeHash($"csv\n{request.Content}");
        if (await _importBatchRepository.ExistsByContentHashAsync(userId, contentHash, cancellationToken))
        {
            return Result<ImportBatchDto>.Failure("Este arquivo já foi importado.");
        }

        var rows = await ParseAndValidateAsync(
            userId,
            ParseCsv(request.Content),
            new ImportDefaults(request.DefaultAccountId, request.DefaultCategoryId, request.AmountMode),
            cancellationToken);
        return await CommitRowsAsync(
            userId,
            rows,
            string.IsNullOrWhiteSpace(request.FileName) ? "import.csv" : request.FileName.Trim(),
            FileImportType.Csv,
            contentHash,
            "Não foi possível importar o CSV porque nenhuma linha válida foi encontrada.",
            cancellationToken);
    }

    public async Task<CsvImportPreviewDto> PreviewExcelAsync(
        Guid userId,
        ExcelPreviewRequest request,
        CancellationToken cancellationToken)
    {
        var rows = await ParseAndValidateAsync(
            userId,
            ParseExcel(request.ContentBase64, request.WorksheetName),
            new ImportDefaults(request.DefaultAccountId, request.DefaultCategoryId, request.AmountMode),
            cancellationToken);

        return BuildPreview(rows);
    }

    public async Task<Result<ImportBatchDto>> CommitExcelAsync(
        Guid userId,
        CommitExcelImportRequest request,
        CancellationToken cancellationToken)
    {
        var contentHash = ComputeHash($"excel\n{request.ContentBase64}");
        if (await _importBatchRepository.ExistsByContentHashAsync(userId, contentHash, cancellationToken))
        {
            return Result<ImportBatchDto>.Failure("Este arquivo já foi importado.");
        }

        var rows = await ParseAndValidateAsync(
            userId,
            ParseExcel(request.ContentBase64, request.WorksheetName),
            new ImportDefaults(request.DefaultAccountId, request.DefaultCategoryId, request.AmountMode),
            cancellationToken);
        return await CommitRowsAsync(
            userId,
            rows,
            string.IsNullOrWhiteSpace(request.FileName) ? "import.xlsx" : request.FileName.Trim(),
            FileImportType.Excel,
            contentHash,
            "Não foi possível importar o Excel porque nenhuma linha válida foi encontrada.",
            cancellationToken);
    }

    public async Task<CsvImportPreviewDto> PreviewCardStatementAsync(
        Guid userId,
        CardStatementPreviewRequest request,
        CancellationToken cancellationToken)
    {
        var content = ExtractCardStatementContent(request.FileName, request.Content, request.ContentBase64);
        var rows = await ParseAndValidateAsync(
            userId,
            ParseCardStatement(content, request.AccountId, request.DueDate, request.IsPaid, request.PaymentDate),
            new ImportDefaults(request.AccountId, request.DefaultCategoryId, ImportAmountMode.AllExpense),
            cancellationToken);

        return BuildPreview(rows);
    }

    public async Task<Result<ImportBatchDto>> CommitCardStatementAsync(
        Guid userId,
        CommitCardStatementImportRequest request,
        CancellationToken cancellationToken)
    {
        var contentHash = ComputeHash(
            $"card-statement\n{request.ContentBase64 ?? request.Content}");
        if (await _importBatchRepository.ExistsByContentHashAsync(userId, contentHash, cancellationToken))
        {
            return Result<ImportBatchDto>.Failure("Este arquivo já foi importado.");
        }

        var content = ExtractCardStatementContent(request.FileName, request.Content, request.ContentBase64);
        var rows = await ParseAndValidateAsync(
            userId,
            ParseCardStatement(content, request.AccountId, request.DueDate, request.IsPaid, request.PaymentDate),
            new ImportDefaults(request.AccountId, request.DefaultCategoryId, ImportAmountMode.AllExpense),
            cancellationToken);

        return await CommitRowsAsync(
            userId,
            rows,
            string.IsNullOrWhiteSpace(request.FileName) ? "card-statement.txt" : request.FileName.Trim(),
            FileImportType.Pdf,
            contentHash,
            "Não foi possível importar o PDF porque nenhum lançamento válido foi encontrado.",
            cancellationToken);
    }

    public async Task<IReadOnlyList<ImportBatchDto>> GetHistoryAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var batches = await _importBatchRepository.GetAllAsync(userId, cancellationToken);
        return batches.Select(MapToDto).ToList();
    }

    private async Task<IReadOnlyList<CsvImportRowPreviewDto>> ParseAndValidateAsync(
        Guid userId,
        List<List<string>> records,
        ImportDefaults defaults,
        CancellationToken cancellationToken)
    {
        if (records.Count == 0)
        {
            return Array.Empty<CsvImportRowPreviewDto>();
        }

        var header = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var columnIndex = 0; columnIndex < records[0].Count; columnIndex++)
        {
            var name = StripBom(records[0][columnIndex]).Trim();
            if (!string.IsNullOrEmpty(name))
            {
                header.TryAdd(name, columnIndex);
            }
        }

        var missingColumns = RequiredColumns
            .Where(column => !HasColumn(header, column))
            .ToList();

        // Loaded once: suggestions resolve by name, and per-row lookups would be one query each.
        var expenseCategoriesByName = (await _categoryRepository.GetAllAsync(userId, cancellationToken))
            .Where(item => item.Type is CategoryType.Expense or CategoryType.Both)
            .GroupBy(item => CategorySuggestions.Normalize(item.Name))
            .ToDictionary(group => group.Key, group => group.First());

        var rows = new List<CsvImportRowPreviewDto>();
        var hashesInFile = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 1; index < records.Count; index++)
        {
            var values = records[index];
            var errors = new List<string>();
            errors.AddRange(missingColumns.Select(column =>
                $"Coluna obrigatória ausente: '{ColumnLabel(column)}'."));

            var description = GetValue(values, header, "description").Trim();
            if (string.IsNullOrWhiteSpace(description))
            {
                errors.Add("Descrição é obrigatória.");
            }

            var signedAmount = TryParseDecimal(GetValue(values, header, "amount"));
            if (signedAmount is null or 0)
            {
                errors.Add("Valor deve ser diferente de zero.");
            }

            var typeValue = GetValue(values, header, "type");
            var type = TryParseTransactionType(typeValue);
            if (type is null && string.IsNullOrWhiteSpace(typeValue) && signedAmount is not null)
            {
                type = ResolveType(signedAmount.Value, defaults.AmountMode);
            }

            if (type is null)
            {
                errors.Add("Tipo deve ser Receita ou Despesa.");
            }

            // Statement credits such as "Pagamento recebido" are not transactions, they settle the card.
            if (defaults.AmountMode == ImportAmountMode.CardStatement &&
                signedAmount < 0 &&
                IsCreditCardPaymentDescription(description))
            {
                continue;
            }

            decimal? amount = signedAmount is null ? null : Math.Abs(signedAmount.Value);

            var date = TryParseDate(GetValue(values, header, "date"));
            if (date is null)
            {
                errors.Add("Data inválida. Use dd/MM/yyyy ou yyyy-MM-dd.");
            }

            var dueDateValue = GetValue(values, header, "dueDate");
            var dueDate = TryParseOptionalDate(dueDateValue);
            if (!string.IsNullOrWhiteSpace(dueDateValue) && dueDate is null)
            {
                errors.Add("Vencimento inválido. Use dd/MM/yyyy ou yyyy-MM-dd.");
            }

            var paymentDateValue = GetValue(values, header, "paymentDate");
            var paymentDate = TryParseOptionalDate(paymentDateValue);
            if (!string.IsNullOrWhiteSpace(paymentDateValue) && paymentDate is null)
            {
                errors.Add("Data de pagamento inválida. Use dd/MM/yyyy ou yyyy-MM-dd.");
            }

            var isPaidValue = GetValue(values, header, "isPaid");
            var parsedIsPaid = TryParseOptionalBool(isPaidValue);
            if (!string.IsNullOrWhiteSpace(isPaidValue) && parsedIsPaid is null)
            {
                errors.Add("Coluna 'pago' deve ser sim/não.");
            }

            // A payment date on its own already means the row was paid.
            var isPaid = parsedIsPaid ?? (paymentDate is not null);

            if (isPaid)
            {
                paymentDate ??= date;
            }
            else
            {
                paymentDate = null;
            }

            var accountId = TryParseGuid(GetValue(values, header, "accountId")) ?? defaults.AccountId;
            if (accountId is null ||
                await _accountRepository.GetByIdAsync(userId, accountId.Value, cancellationToken) is null)
            {
                errors.Add("Selecione uma conta padrão para as linhas sem conta.");
            }

            var categoryIdValue = GetValue(values, header, "categoryId");
            var categoryId = TryParseGuid(categoryIdValue);
            var category = categoryId is null
                ? null
                : await _categoryRepository.GetByIdAsync(userId, categoryId.Value, cancellationToken);
            var categorySource = category is null ? ImportCategorySource.None : ImportCategorySource.File;

            if (category is null &&
                string.IsNullOrWhiteSpace(categoryIdValue) &&
                type.HasValue &&
                !string.IsNullOrWhiteSpace(description))
            {
                var matchingRule = await _categoryKeywordRuleRepository.FindMatchAsync(
                    userId,
                    description,
                    type.Value,
                    cancellationToken);

                category = matchingRule?.Category;
                categoryId = matchingRule?.CategoryId;
                if (category is not null)
                {
                    categorySource = ImportCategorySource.Rule;
                }
            }

            // Guessing from the merchant name comes before the chosen default, otherwise a single
            // default swallows the whole file and every row lands in the same category.
            if (category is null && type == TransactionType.Expense)
            {
                var suggestedName = CategorySuggestions.Suggest(description);
                if (suggestedName is not null &&
                    expenseCategoriesByName.TryGetValue(
                        CategorySuggestions.Normalize(suggestedName),
                        out var suggested))
                {
                    category = suggested;
                    categoryId = suggested.Id;
                    categorySource = ImportCategorySource.Suggestion;
                }
            }

            if (category is null && defaults.CategoryId is not null)
            {
                categoryId = defaults.CategoryId.Value;
                category = await _categoryRepository.GetByIdAsync(userId, categoryId.Value, cancellationToken);
                if (category is not null)
                {
                    categorySource = ImportCategorySource.Default;
                }
            }

            if (category is null &&
                categoryId is null &&
                type == TransactionType.Expense &&
                expenseCategoriesByName.TryGetValue("outros", out var others))
            {
                category = others;
                categoryId = others.Id;
                categorySource = ImportCategorySource.Fallback;
            }

            if (category is null)
            {
                categorySource = ImportCategorySource.None;
            }

            if (category is null)
            {
                errors.Add("Sem categoria. Escolha uma categoria padrão ou crie uma regra de palavra-chave.");
            }
            else if (type.HasValue &&
                     category.Type != CategoryType.Both &&
                     (type == TransactionType.Income && category.Type != CategoryType.Income ||
                      type == TransactionType.Expense && category.Type != CategoryType.Expense))
            {
                errors.Add($"Categoria '{category.Name}' não aceita lançamentos do tipo {TypeLabel(type.Value)}.");
            }

            string? importHash = null;
            if (amount.HasValue &&
                type.HasValue &&
                date.HasValue &&
                accountId.HasValue &&
                categoryId.HasValue)
            {
                importHash = ComputeRowHash(
                    accountId.Value,
                    categoryId.Value,
                    description,
                    amount.Value,
                    type.Value,
                    date.Value,
                    dueDate,
                    isPaid,
                    paymentDate);

                // Rows repeated inside the same file are caught here; the database check is
                // deferred to one batched query after the loop, because one existence query per
                // row turns a 300-line statement into 300 round-trips.
                if (!hashesInFile.Add(importHash))
                {
                    errors.Add(AlreadyImportedError);
                }
            }

            rows.Add(new CsvImportRowPreviewDto(
                index + 1,
                description,
                amount,
                type,
                date,
                accountId,
                categoryId,
                dueDate,
                isPaid,
                paymentDate,
                importHash,
                categorySource,
                errors));
        }

        var alreadyImported = await GetAlreadyImportedHashesAsync(userId, rows, cancellationToken);
        if (alreadyImported.Count == 0)
        {
            return rows;
        }

        // Rows that already failed are skipped: a row repeated inside the file carries the message
        // from the loop above and must not receive it twice.
        return rows
            .Select(row => row.Errors.Count == 0 &&
                           row.ImportHash is not null &&
                           alreadyImported.Contains(row.ImportHash)
                ? row with { Errors = row.Errors.Append(AlreadyImportedError).ToList() }
                : row)
            .ToList();
    }

    private async Task<IReadOnlySet<string>> GetAlreadyImportedHashesAsync(
        Guid userId,
        IReadOnlyList<CsvImportRowPreviewDto> rows,
        CancellationToken cancellationToken)
    {
        var hashes = rows
            .Where(row => row.ImportHash is not null && row.Errors.Count == 0)
            .Select(row => row.ImportHash!)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        return hashes.Count == 0
            ? new HashSet<string>(StringComparer.Ordinal)
            : await _transactionRepository.GetExistingImportHashesAsync(userId, hashes, cancellationToken);
    }

    private async Task<Result<ImportBatchDto>> CommitRowsAsync(
        Guid userId,
        IReadOnlyList<CsvImportRowPreviewDto> rows,
        string fileName,
        FileImportType fileType,
        string contentHash,
        string emptyRowsError,
        CancellationToken cancellationToken)
    {
        var validRows = rows.Where(row => row.Errors.Count == 0).ToList();
        if (validRows.Count == 0)
        {
            return Result<ImportBatchDto>.Failure(emptyRowsError);
        }

        var batch = new ImportBatch
        {
            UserId = userId,
            FileName = fileName,
            ContentHash = contentHash,
            FileType = fileType,
            ImportedAt = DateTime.UtcNow,
            TotalRows = rows.Count,
            SuccessRows = validRows.Count,
            FailedRows = rows.Count - validRows.Count,
            IncomeAmount = validRows
                .Where(row => row.Type == TransactionType.Income)
                .Sum(row => row.Amount!.Value),
            ExpenseAmount = validRows
                .Where(row => row.Type == TransactionType.Expense)
                .Sum(row => row.Amount!.Value),
            Status = FileImportStatus.Completed
        };

        await _importBatchRepository.AddAsync(batch, cancellationToken);

        foreach (var row in validRows)
        {
            await _transactionRepository.AddAsync(new Transaction
            {
                UserId = userId,
                AccountId = row.AccountId!.Value,
                CategoryId = row.CategoryId!.Value,
                Description = row.Description,
                Amount = row.Amount!.Value,
                Type = row.Type!.Value,
                Date = row.Date!.Value,
                DueDate = row.DueDate,
                IsPaid = row.IsPaid ?? false,
                PaymentDate = row.PaymentDate,
                ImportHash = row.ImportHash
            }, cancellationToken);
        }

        await _transactionRepository.SaveChangesAsync(cancellationToken);

        return Result<ImportBatchDto>.Success(MapToDto(batch));
    }

    private static string ComputeRowHash(
        Guid accountId,
        Guid categoryId,
        string description,
        decimal amount,
        TransactionType type,
        DateOnly date,
        DateOnly? dueDate,
        bool isPaid,
        DateOnly? paymentDate)
    {
        var canonicalValue = string.Join(
            "|",
            accountId.ToString("N"),
            categoryId.ToString("N"),
            description.Trim().ToUpperInvariant(),
            amount.ToString("0.00", CultureInfo.InvariantCulture),
            type,
            date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            dueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty,
            isPaid,
            paymentDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty);

        return ComputeHash(canonicalValue);
    }

    private static string ComputeHash(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }

    private static List<List<string>> ParseExcel(string contentBase64, string? worksheetName)
    {
        var bytes = Convert.FromBase64String(contentBase64);
        using var stream = new MemoryStream(bytes);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);

        var sharedStrings = ReadSharedStrings(archive);
        var sheetPath = ResolveWorksheetPath(archive, worksheetName);
        var sheetEntry = archive.GetEntry(sheetPath)
            ?? throw new InvalidOperationException($"Worksheet '{sheetPath}' was not found.");

        using var sheetStream = sheetEntry.Open();
        var document = XDocument.Load(sheetStream);
        XNamespace main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

        var rows = new List<List<string>>();
        foreach (var rowElement in document.Descendants(main + "row"))
        {
            var values = new List<string>();
            foreach (var cellElement in rowElement.Elements(main + "c"))
            {
                var columnIndex = GetColumnIndex((string?)cellElement.Attribute("r"));
                while (values.Count < columnIndex)
                {
                    values.Add(string.Empty);
                }

                values.Add(ReadCellValue(cellElement, sharedStrings, main));
            }

            if (values.Any(value => !string.IsNullOrWhiteSpace(value)))
            {
                rows.Add(values);
            }
        }

        return rows;
    }

    private static List<List<string>> ParseCardStatement(
        string content,
        Guid accountId,
        DateOnly dueDate,
        bool isPaid,
        DateOnly? paymentDate)
    {
        var rows = new List<List<string>>
        {
            new()
            {
                "description",
                "amount",
                "type",
                "date",
                "accountId",
                "categoryId",
                "dueDate",
                "isPaid",
                "paymentDate"
            }
        };

        foreach (var line in content.Replace("\r\n", "\n").Split('\n'))
        {
            var trimmed = NormalizeWhitespace(line);
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            var match = CardStatementLineRegex.Match(trimmed);
            if (!match.Success)
            {
                if (ShouldIgnoreCardStatementLine(trimmed))
                {
                    continue;
                }

                continue;
            }

            var parsedDate = ParseCardStatementDate(match.Groups["date"].Value, dueDate);
            var parsedAmount = ParseCardStatementAmount(match.Groups["amount"].Value);
            if (parsedDate is null || parsedAmount is null or <= 0)
            {
                continue;
            }

            rows.Add(new List<string>
            {
                match.Groups["description"].Value.Trim(),
                parsedAmount.Value.ToString(CultureInfo.InvariantCulture),
                TransactionType.Expense.ToString(),
                parsedDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                accountId.ToString(),
                string.Empty,
                dueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                isPaid.ToString(CultureInfo.InvariantCulture),
                isPaid ? (paymentDate ?? dueDate).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : string.Empty
            });
        }

        return rows;
    }

    private static string ExtractCardStatementContent(string fileName, string content, string? contentBase64)
    {
        if (string.IsNullOrWhiteSpace(contentBase64))
        {
            return content;
        }

        var bytes = Convert.FromBase64String(RemoveDataUrlPrefix(contentBase64));
        var isPdf = fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) || IsPdf(bytes);
        if (!isPdf)
        {
            return Encoding.UTF8.GetString(bytes);
        }

        using var document = PdfDocument.Open(bytes);
        var builder = new StringBuilder();
        foreach (var page in document.GetPages())
        {
            builder.AppendLine(ContentOrderTextExtractor.GetText(page));
        }

        return builder.ToString();
    }

    private static string RemoveDataUrlPrefix(string contentBase64)
    {
        var commaIndex = contentBase64.IndexOf(',');
        return commaIndex >= 0 ? contentBase64[(commaIndex + 1)..] : contentBase64;
    }

    private static bool IsPdf(byte[] bytes)
    {
        return bytes.Length >= 5 &&
               bytes[0] == '%' &&
               bytes[1] == 'P' &&
               bytes[2] == 'D' &&
               bytes[3] == 'F' &&
               bytes[4] == '-';
    }

    private static string NormalizeWhitespace(string value)
    {
        return string.Join(' ', value.Split(Array.Empty<char>(), StringSplitOptions.RemoveEmptyEntries));
    }

    private static bool ShouldIgnoreCardStatementLine(string line)
    {
        var normalized = line.ToLowerInvariant();
        return normalized.StartsWith("data ") ||
               normalized.Contains("total") ||
               normalized.Contains("pagamento") ||
               normalized.Contains("vencimento") ||
               normalized.Contains("fatura");
    }

    private static DateOnly? ParseCardStatementDate(string value, DateOnly dueDate)
    {
        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var isoDate))
        {
            return isoDate;
        }

        var formats = new[] { "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy", "dd.MM.yyyy", "d.M.yyyy" };
        if (DateOnly.TryParseExact(value, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fullDate))
        {
            return fullDate;
        }

        var separator = value.Contains('/') ? '/' : value.Contains('-') ? '-' : '.';
        var parts = value.Split(separator);
        if (parts.Length != 2 ||
            !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var day) ||
            !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var month))
        {
            return null;
        }

        var year = dueDate.Year;
        if (dueDate.Month == 1 && month == 12)
        {
            year--;
        }

        try
        {
            return new DateOnly(year, month, day);
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    private static decimal? ParseCardStatementAmount(string value)
    {
        var normalized = value
            .Replace("R$", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Trim();

        if (normalized.Contains(','))
        {
            normalized = normalized.Replace(".", string.Empty).Replace(',', '.');
        }

        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed)
            ? Math.Abs(parsed)
            : null;
    }

    private static IReadOnlyList<string> ReadSharedStrings(ZipArchive archive)
    {
        var entry = archive.GetEntry("xl/sharedStrings.xml");
        if (entry is null)
        {
            return Array.Empty<string>();
        }

        using var stream = entry.Open();
        var document = XDocument.Load(stream);
        XNamespace main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

        return document
            .Descendants(main + "si")
            .Select(item => string.Concat(item.Descendants(main + "t").Select(text => text.Value)))
            .ToList();
    }

    private static string ResolveWorksheetPath(ZipArchive archive, string? worksheetName)
    {
        var workbookEntry = archive.GetEntry("xl/workbook.xml")
            ?? throw new InvalidOperationException("Excel workbook.xml was not found.");
        var relationshipsEntry = archive.GetEntry("xl/_rels/workbook.xml.rels")
            ?? throw new InvalidOperationException("Excel workbook relationships were not found.");

        using var workbookStream = workbookEntry.Open();
        using var relationshipsStream = relationshipsEntry.Open();
        var workbook = XDocument.Load(workbookStream);
        var relationships = XDocument.Load(relationshipsStream);

        XNamespace main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        XNamespace rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        XNamespace packageRel = "http://schemas.openxmlformats.org/package/2006/relationships";

        var sheet = workbook
            .Descendants(main + "sheet")
            .FirstOrDefault(candidate =>
                string.IsNullOrWhiteSpace(worksheetName) ||
                string.Equals((string?)candidate.Attribute("name"), worksheetName, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("Requested worksheet was not found.");

        var relationshipId = (string?)sheet.Attribute(rel + "id")
            ?? throw new InvalidOperationException("Worksheet relationship id was not found.");
        var target = relationships
            .Descendants(packageRel + "Relationship")
            .FirstOrDefault(relationship => (string?)relationship.Attribute("Id") == relationshipId)
            ?.Attribute("Target")
            ?.Value
            ?? throw new InvalidOperationException("Worksheet target was not found.");

        return target.StartsWith("xl/", StringComparison.OrdinalIgnoreCase)
            ? target
            : $"xl/{target.TrimStart('/')}";
    }

    private static int GetColumnIndex(string? cellReference)
    {
        if (string.IsNullOrWhiteSpace(cellReference))
        {
            return 0;
        }

        var index = 0;
        foreach (var current in cellReference.TakeWhile(char.IsLetter))
        {
            index *= 26;
            index += char.ToUpperInvariant(current) - 'A' + 1;
        }

        return Math.Max(0, index - 1);
    }

    private static string ReadCellValue(
        XElement cellElement,
        IReadOnlyList<string> sharedStrings,
        XNamespace main)
    {
        var cellType = (string?)cellElement.Attribute("t");
        if (cellType == "inlineStr")
        {
            return string.Concat(cellElement.Descendants(main + "t").Select(text => text.Value));
        }

        var value = cellElement.Element(main + "v")?.Value ?? string.Empty;
        if (cellType == "s" &&
            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var sharedStringIndex) &&
            sharedStringIndex >= 0 &&
            sharedStringIndex < sharedStrings.Count)
        {
            return sharedStrings[sharedStringIndex];
        }

        return value;
    }

    private static CsvImportPreviewDto BuildPreview(IReadOnlyList<CsvImportRowPreviewDto> rows)
    {
        var validRows = rows.Count(row => row.Errors.Count == 0);
        return new CsvImportPreviewDto(rows.Count, validRows, rows.Count - validRows, rows);
    }

    private static List<List<string>> ParseCsv(string content)
    {
        content = StripBom(content);

        var rows = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var separator = DetectSeparator(content);

        for (var index = 0; index < content.Length; index++)
        {
            var current = content[index];
            if (current == '"')
            {
                if (inQuotes && index + 1 < content.Length && content[index + 1] == '"')
                {
                    field.Append('"');
                    index++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (current == separator && !inQuotes)
            {
                row.Add(field.ToString());
                field.Clear();
            }
            else if ((current == '\n' || current == '\r') && !inQuotes)
            {
                if (current == '\r' && index + 1 < content.Length && content[index + 1] == '\n')
                {
                    index++;
                }

                row.Add(field.ToString());
                field.Clear();
                if (row.Any(value => !string.IsNullOrWhiteSpace(value)))
                {
                    rows.Add(row);
                }
                row = new List<string>();
            }
            else
            {
                field.Append(current);
            }
        }

        row.Add(field.ToString());
        if (row.Any(value => !string.IsNullOrWhiteSpace(value)))
        {
            rows.Add(row);
        }

        return rows;
    }

    private static string GetValue(IReadOnlyList<string> values, Dictionary<string, int> header, string column)
    {
        if (!ColumnAliases.TryGetValue(column, out var aliases))
        {
            aliases = new[] { column };
        }

        foreach (var alias in aliases)
        {
            if (header.TryGetValue(alias, out var index) && index < values.Count)
            {
                return values[index];
            }
        }

        return string.Empty;
    }

    private static bool HasColumn(Dictionary<string, int> header, string column)
    {
        if (!ColumnAliases.TryGetValue(column, out var aliases))
        {
            aliases = new[] { column };
        }

        return aliases.Any(header.ContainsKey);
    }

    private static decimal? TryParseDecimal(string value)
    {
        var normalized = value
            .Replace("R$", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace(NonBreakingSpace, string.Empty)
            .Replace(" ", string.Empty)
            .Trim();

        if (string.IsNullOrWhiteSpace(normalized))
        {
            return null;
        }

        // Accounting notation: (120,50) means -120,50.
        var isNegative = false;
        if (normalized.StartsWith('(') && normalized.EndsWith(')'))
        {
            isNegative = true;
            normalized = normalized[1..^1];
        }

        // The separator that appears last is the decimal one; anything else groups thousands.
        var lastComma = normalized.LastIndexOf(',');
        var lastDot = normalized.LastIndexOf('.');

        if (lastComma >= 0 && lastComma > lastDot)
        {
            normalized = normalized.Replace(".", string.Empty).Replace(',', '.');
        }
        else if (lastDot >= 0)
        {
            normalized = normalized.Replace(",", string.Empty);
        }

        if (!decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
        {
            return null;
        }

        return isNegative ? -parsed : parsed;
    }

    private static DateOnly? TryParseDate(string value)
    {
        // Bank exports often carry a time component ("2026-06-01 00:00:00"); only the date matters.
        var normalized = value.Trim().Split(' ', 'T')[0];
        var formats = new[]
        {
            "yyyy-MM-dd", "yyyy/MM/dd",
            "dd/MM/yyyy", "d/M/yyyy", "dd/MM/yy", "d/M/yy",
            "dd-MM-yyyy", "d-M-yyyy",
            "dd.MM.yyyy", "d.M.yyyy"
        };

        if (DateOnly.TryParseExact(
                normalized,
                formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsed))
        {
            return parsed;
        }

        // Excel stores dates as a day count since 1899-12-30 and exports them as a bare number.
        if (double.TryParse(
                normalized,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var excelSerialDate) &&
            excelSerialDate is >= 1 and <= 2_958_465)
        {
            try
            {
                return DateOnly.FromDateTime(
                    new DateTime(1899, 12, 30).AddDays(excelSerialDate));
            }
            catch (ArgumentOutOfRangeException)
            {
                return null;
            }
        }

        return null;
    }

    private static DateOnly? TryParseOptionalDate(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : TryParseDate(value);
    }

    private static bool? TryParseOptionalBool(string value)
    {
        var normalized = value.Trim().ToLowerInvariant();

        return normalized switch
        {
            "" => null,
            "true" or "1" or "sim" or "s" or "yes" or "y" or "x" or "pago" => true,
            "false" or "0" or "nao" or "não" or "n" or "no" or "pendente" => false,
            _ => null
        };
    }

    /// <summary>
    /// Spreadsheets exported in pt-BR use ';' because ',' is the decimal separator.
    /// Picks whichever candidate appears most often outside quotes in the header line.
    /// </summary>
    private static char DetectSeparator(string content)
    {
        var headerLine = content
            .Split('\n')
            .Select(line => line.Trim('\r'))
            .FirstOrDefault(line => !string.IsNullOrWhiteSpace(line));

        if (headerLine is null)
        {
            return ',';
        }

        var counts = new Dictionary<char, int> { [','] = 0, [';'] = 0, ['\t'] = 0 };
        var inQuotes = false;

        foreach (var current in headerLine)
        {
            if (current == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (!inQuotes && counts.ContainsKey(current))
            {
                counts[current]++;
            }
        }

        var best = counts.OrderByDescending(entry => entry.Value).First();
        return best.Value == 0 ? ',' : best.Key;
    }

    private static string StripBom(string value)
    {
        return value.TrimStart(ByteOrderMark);
    }

    private static TransactionType? ResolveType(decimal signedAmount, ImportAmountMode mode)
    {
        return mode switch
        {
            ImportAmountMode.AllExpense => TransactionType.Expense,
            ImportAmountMode.AllIncome => TransactionType.Income,
            ImportAmountMode.BankStatement => signedAmount < 0 ? TransactionType.Expense : TransactionType.Income,
            _ => signedAmount < 0 ? TransactionType.Income : TransactionType.Expense
        };
    }

    private static TransactionType? TryParseTransactionType(string value)
    {
        var normalized = value.Trim().ToLowerInvariant();

        return normalized switch
        {
            "" => null,
            "expense" or "despesa" or "saida" or "saída" or "debito" or "débito" or "d" => TransactionType.Expense,
            "income" or "receita" or "entrada" or "credito" or "crédito" or "c" => TransactionType.Income,
            _ => TryParseEnum<TransactionType>(value)
        };
    }

    private static string TypeLabel(TransactionType type)
    {
        return type == TransactionType.Income ? "receita" : "despesa";
    }

    private static string ColumnLabel(string column)
    {
        return column switch
        {
            "description" => "descricao",
            "amount" => "valor",
            "date" => "data",
            _ => column
        };
    }

    private sealed record ImportDefaults(
        Guid? AccountId,
        Guid? CategoryId,
        ImportAmountMode AmountMode);

    private static Guid? TryParseGuid(string value)
    {
        return Guid.TryParse(value, out var parsed) ? parsed : null;
    }

    private static bool IsCreditCardPaymentDescription(string description)
    {
        var normalized = description.ToLowerInvariant();
        return normalized.Contains("pagamento") ||
               normalized.Contains("payment") ||
               normalized.Contains("recebido");
    }

    private static TEnum? TryParseEnum<TEnum>(string value)
        where TEnum : struct
    {
        return Enum.TryParse<TEnum>(value, true, out var parsed) ? parsed : null;
    }

    private static ImportBatchDto MapToDto(ImportBatch batch)
    {
        return new ImportBatchDto(
            batch.Id,
            batch.FileName,
            batch.FileType,
            batch.ImportedAt,
            batch.TotalRows,
            batch.SuccessRows,
            batch.FailedRows,
            batch.IncomeAmount,
            batch.ExpenseAmount,
            batch.Status);
    }
}
