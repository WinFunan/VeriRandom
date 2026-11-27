using System.IO.Compression;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MiniExcelLibs;
using QRCoder;
using SecRandom.Core.Services.Security.Fido2;
using SecRandom.Services.RosterTransfer.Relay;

namespace SecRandom.Services.RosterTransfer;

public enum RosterCloudTransferMode
{
    QuickQr,
    OfflineQr,
    SessionCode
}

public sealed record RosterCloudTransferInfo(
    RosterCloudTransferMode Mode,
    string? TransferId,
    string? UploadToken,
    string? PairingUrl,
    string? SessionCode,
    DateTimeOffset ExpiresAt,
    long PayloadBytes,
    int RecordCount);

public sealed record RosterSyncImportResult(RosterTransferDocument Document, string FileName);

/// <summary>
/// Encrypts device-transfer archives locally and uploads only the encrypted archive to the self-hosted sync relay.
/// </summary>
public sealed class RosterSyncTransferService(
    IHttpClientFactory httpClientFactory,
    ISyncRelayEndpointStore endpointStore)
{
    private const string HttpClientName = "sync-relay";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<RosterCloudTransferInfo> CreateAsync(
        RosterTransferDocument document,
        IReadOnlyList<Dictionary<string, object?>> fileRows,
        RosterCloudTransferMode mode,
        SyncTransferContentType contentType = SyncTransferContentType.Roster,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(fileRows);
        if (mode == RosterCloudTransferMode.OfflineQr)
            throw new ArgumentException("Offline QR transfer is local to the desktop client", nameof(mode));

        EnsureConfigured();

        if (contentType != SyncTransferContentType.Roster)
            throw new ArgumentOutOfRangeException(nameof(contentType), "Roster exports must use the roster content type.");

        var archive = await Task.Run(() => CreateRosterArchive(document, fileRows), cancellationToken);
        return await CreateEncryptedTransferAsync(archive, mode, contentType, document.Rows.Count, cancellationToken);
    }

    /// <summary>
    /// Creates a transfer for a settings or full-data file. The nested package manifest keeps
    /// the content type explicit without changing the legacy roster archive format.
    /// </summary>
    public async Task<RosterCloudTransferInfo> CreateFileAsync(
        SyncTransferPackage package,
        RosterCloudTransferMode mode,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(package);
        if (package.ContentType == SyncTransferContentType.Roster)
            throw new ArgumentOutOfRangeException(nameof(package), "Roster transfers use the legacy roster export path.");
        if (mode == RosterCloudTransferMode.OfflineQr)
            throw new ArgumentException("Offline QR transfer is local to the desktop client", nameof(mode));

        EnsureConfigured();

        SyncTransferLimits.EnsurePayloadSize(package.Content.LongLength, "source file");
        var archive = await Task.Run(() => CreateFileArchive(package), cancellationToken);
        return await CreateEncryptedTransferAsync(archive, mode, package.ContentType, 0, cancellationToken);
    }

    private async Task<RosterCloudTransferInfo> CreateEncryptedTransferAsync(
        byte[] archive,
        RosterCloudTransferMode mode,
        SyncTransferContentType contentType,
        int recordCount,
        CancellationToken cancellationToken)
    {
        SyncTransferLimits.EnsurePayloadSize(archive.LongLength, "transfer archive");
        var baseUri = RequireBaseUri();
        var contentTypeName = ContentTypeName(contentType);
        RelayEnvelope envelope;
        byte[]? quickKey = null;
        string? sessionCode = null;
        if (mode == RosterCloudTransferMode.QuickQr)
        {
            quickKey = RelayEnvelopeCrypto.CreateMasterKey();
            envelope = RelayEnvelopeCrypto.Encrypt(archive, quickKey, contentTypeName);
        }
        else
        {
            sessionCode = RelaySessionCode.Create();
            var context = RelaySessionCode.HashBytes(sessionCode);
            envelope = await RelayEnvelopeCrypto.EncryptWithPasswordAsync(
                    archive, sessionCode, contentTypeName, context, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }

        var ciphertext = Base64Url.Decode(envelope.Ciphertext);
        var payload = JsonSerializer.SerializeToUtf8Bytes(envelope, JsonOptions);
        SyncTransferLimits.EnsurePayloadSize(payload.LongLength, "encrypted transfer");
        var createRequest = new RelayCreateRequest(
            mode == RosterCloudTransferMode.QuickQr ? "quick" : "session",
            contentTypeName,
            ciphertext.LongLength,
            Convert.ToHexString(SHA256.HashData(ciphertext)).ToLowerInvariant(),
            sessionCode is null ? null : RelaySessionCode.HashHex(sessionCode));

        using var client = httpClientFactory.CreateClient(HttpClientName);
        using var createResponse = await client.PostAsJsonAsync(
                new Uri(baseUri, "v1/transfers"), createRequest, JsonOptions, cancellationToken)
            .ConfigureAwait(false);
        await EnsureSuccessAsync(createResponse, cancellationToken).ConfigureAwait(false);
        var created = await createResponse.Content
                          .ReadFromJsonAsync<RelayCreateResponse>(JsonOptions, cancellationToken)
                          .ConfigureAwait(false)
                      ?? throw new InvalidOperationException("Sync relay returned an empty transfer response");

        try
        {
            using var payloadContent = new ByteArrayContent(payload);
            payloadContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
            payloadContent.Headers.ContentLength = payload.LongLength;
            using var uploadRequest = new HttpRequestMessage(
                HttpMethod.Put,
                new Uri(baseUri, $"v1/transfers/{Uri.EscapeDataString(created.Id)}/payload"))
            {
                Content = payloadContent
            };
            uploadRequest.Headers.Add("X-VeriRandom-Upload-Token", created.UploadToken);
            using var uploadResponse = await client
                .SendAsync(uploadRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);
            await EnsureSuccessAsync(uploadResponse, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            var incompleteTransfer = new RosterCloudTransferInfo(mode, created.Id, created.UploadToken, null, null,
                created.ExpiresAt, payload.LongLength, recordCount);
            try
            {
                await RevokeAsync(incompleteTransfer, CancellationToken.None).ConfigureAwait(false);
            }
            catch
            {
                // The relay retains its short expiry as the last-resort cleanup path.
            }
            throw;
        }

        var pairingUrl = mode == RosterCloudTransferMode.QuickQr
            ? $"{baseUri.GetLeftPart(UriPartial.Path).TrimEnd('/')}/#t={Uri.EscapeDataString(created.Id)}&k={Uri.EscapeDataString(Base64Url.Encode(quickKey!))}"
            : null;
        return new RosterCloudTransferInfo(mode, created.Id, created.UploadToken, pairingUrl, sessionCode,
            created.ExpiresAt, payload.LongLength, recordCount);
    }

    public async Task RevokeAsync(RosterCloudTransferInfo transfer, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(transfer.TransferId) || string.IsNullOrWhiteSpace(transfer.UploadToken))
            return;
        // Cleanup is best-effort and must never resurrect a channel the user just unconfigured; the relay's
        // short expiry is the fallback.
        if (!TryGetBaseUri(out var baseUri))
            return;
        using var client = httpClientFactory.CreateClient(HttpClientName);
        using var request = new HttpRequestMessage(HttpMethod.Delete,
            new Uri(baseUri, $"v1/transfers/{Uri.EscapeDataString(transfer.TransferId)}"));
        request.Headers.Add("X-VeriRandom-Upload-Token", transfer.UploadToken);
        using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode && response.StatusCode != System.Net.HttpStatusCode.NotFound)
            await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    ///     The relay address is user-owned infrastructure (like the control-plane address), so it is not gated by
    ///     the SECTL egress switch. An unconfigured address simply disables the two cloud transports; the offline
    ///     QR path never leaves the room and stays available.
    /// </summary>
    private void EnsureConfigured()
    {
        if (!TryGetBaseUri(out _))
            throw new InvalidOperationException("尚未配置名单传输中继地址（设置 · 通用 · 备份），二维码与会话码传输不可用");
    }

    private Uri RequireBaseUri() => TryGetBaseUri(out var baseUri)
        ? baseUri
        : throw new InvalidOperationException("尚未配置名单传输中继地址（设置 · 通用 · 备份），二维码与会话码传输不可用");

    private bool TryGetBaseUri(out Uri baseUri)
    {
        baseUri = null!;
        var current = endpointStore.Current;
        if (!SyncRelayEndpointPolicy.TryValidate(current, out var normalized, out _)
            || string.IsNullOrWhiteSpace(normalized))
            return false;
        baseUri = new Uri(normalized + "/", UriKind.Absolute);
        return true;
    }

    public async Task<RosterSyncImportResult> ImportQuickAsync(string pairingUrl, CancellationToken cancellationToken = default)
    {
        var baseUri = RequireBaseUri();
        if (!TryParseQuickPairing(pairingUrl, out var transferId, out var key))
            throw new InvalidDataException("The QR code is not a quick-transfer pairing code.");

        var envelope = await DownloadEnvelopeAsync(baseUri, transferId, cancellationToken).ConfigureAwait(false);
        return await DecryptRosterArchiveAsync(envelope, key, null, cancellationToken).ConfigureAwait(false);
    }

    public async Task<RosterSyncImportResult> ImportSessionAsync(string sessionCode, CancellationToken cancellationToken = default)
    {
        var (envelope, normalizedCode) = await ResolveSessionAsync(sessionCode, cancellationToken).ConfigureAwait(false);
        return await DecryptRosterArchiveAsync(envelope, null, normalizedCode, cancellationToken).ConfigureAwait(false);
    }

    public async Task<SyncTransferImportResult> ImportQuickPackageAsync(string pairingUrl,
        CancellationToken cancellationToken = default)
    {
        var baseUri = RequireBaseUri();
        if (!TryParseQuickPairing(pairingUrl, out var transferId, out var key))
            throw new InvalidDataException("The QR code is not a quick-transfer pairing code.");

        var envelope = await DownloadEnvelopeAsync(baseUri, transferId, cancellationToken).ConfigureAwait(false);
        return await DecryptFileArchiveAsync(envelope, key, null, cancellationToken).ConfigureAwait(false);
    }

    public async Task<SyncTransferImportResult> ImportSessionPackageAsync(string sessionCode,
        CancellationToken cancellationToken = default)
    {
        var (envelope, normalizedCode) = await ResolveSessionAsync(sessionCode, cancellationToken).ConfigureAwait(false);
        return await DecryptFileArchiveAsync(envelope, null, normalizedCode, cancellationToken).ConfigureAwait(false);
    }

    private async Task<(RelayEnvelope Envelope, string NormalizedCode)> ResolveSessionAsync(string sessionCode,
        CancellationToken cancellationToken)
    {
        var baseUri = RequireBaseUri();
        var normalizedCode = RelaySessionCode.Normalize(sessionCode);
        if (!RelaySessionCode.IsValid(normalizedCode))
            throw new InvalidDataException("The session code must contain 12 letters or digits.");

        using var client = httpClientFactory.CreateClient(HttpClientName);
        using var response = await client.PostAsJsonAsync(
                new Uri(baseUri, "v1/sessions/resolve"),
                new RelayResolveSessionRequest(RelaySessionCode.HashHex(normalizedCode)),
                JsonOptions,
                cancellationToken)
            .ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
        return (await ReadEnvelopeAsync(response.Content, cancellationToken).ConfigureAwait(false), normalizedCode);
    }

    public static byte[] CreatePairingQrPng(string pairingUrl)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(pairingUrl, QRCodeGenerator.ECCLevel.M);
        return new PngByteQRCode(data).GetGraphic(8);
    }

    public static string NormalizeSessionCode(string? code) => RelaySessionCode.Normalize(code);

    public static string FormatSessionCode(string code) => RelaySessionCode.Format(code);

    public static string ContentTypeName(SyncTransferContentType contentType) => contentType switch
    {
        SyncTransferContentType.Roster => "roster",
        SyncTransferContentType.Settings => "settings",
        SyncTransferContentType.AllData => "all-data",
        SyncTransferContentType.TextLibrary => "text-library",
        _ => throw new ArgumentOutOfRangeException(nameof(contentType))
    };

    private static byte[] CreateRosterArchive(RosterTransferDocument document, IReadOnlyList<Dictionary<string, object?>> fileRows)
    {
        var baseName = Path.GetFileNameWithoutExtension(document.FileName);
        const string rosterSuffix = ".secrandom-roster";
        if (baseName.EndsWith(rosterSuffix, StringComparison.OrdinalIgnoreCase))
            baseName = baseName[..^rosterSuffix.Length];
        baseName = SanitizeFileName(string.IsNullOrWhiteSpace(baseName) ? "roster" : baseName);
        var xlsxPath = Path.Combine(Path.GetTempPath(), $"secrandom-sync-{Guid.NewGuid():N}.xlsx");
        try
        {
            MiniExcel.SaveAs(xlsxPath, fileRows);
            var xlsx = File.ReadAllBytes(xlsxPath);
            var csv = Encoding.UTF8.GetBytes(CreateCsv(fileRows));
            SyncTransferLimits.EnsurePayloadSize(xlsx.LongLength, "roster spreadsheet");
            SyncTransferLimits.EnsurePayloadSize(csv.LongLength, "roster CSV");
            using var output = new MemoryStream();
            using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
            {
                var xlsxEntry = archive.CreateEntry($"{baseName}.xlsx", CompressionLevel.Fastest);
                using (var stream = xlsxEntry.Open()) stream.Write(xlsx);
                var csvEntry = archive.CreateEntry($"{baseName}.csv", CompressionLevel.Fastest);
                using (var stream = csvEntry.Open()) stream.Write(csv);
                var documentEntry = archive.CreateEntry("secrandom-roster-transfer.json", CompressionLevel.Fastest);
                using (var stream = documentEntry.Open())
                    JsonSerializer.Serialize(stream, document, JsonOptions);
            }
            var result = output.ToArray();
            SyncTransferLimits.EnsurePayloadSize(result.LongLength, "roster transfer archive");
            return result;
        }
        finally
        {
            if (File.Exists(xlsxPath)) File.Delete(xlsxPath);
        }
    }

    private static string CreateCsv(IReadOnlyList<Dictionary<string, object?>> rows)
    {
        var headers = rows.FirstOrDefault()?.Keys.ToArray() ?? [];
        var lines = new List<string> { string.Join(',', headers.Select(EscapeCsv)) };
        lines.AddRange(rows.Select(row => string.Join(',', headers.Select(header => EscapeCsv(row.GetValueOrDefault(header)?.ToString() ?? string.Empty)))));
        return string.Join(Environment.NewLine, lines);
    }

    private static string EscapeCsv(string value) => $"\"{value.Replace("\"", "\"\"")}\"";

    private static byte[] CreateFileArchive(SyncTransferPackage package)
    {
        var fileName = SanitizeFileName(Path.GetFileName(package.FileName));
        if (string.IsNullOrWhiteSpace(fileName))
            throw new InvalidDataException("The transfer file name is invalid.");

        using var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            var descriptor = new SyncTransferFileDescriptor(1, ContentTypeName(package.ContentType), fileName);
            var manifest = archive.CreateEntry("secrandom-data-transfer.json", CompressionLevel.Fastest);
            using (var stream = manifest.Open())
                JsonSerializer.Serialize(stream, descriptor, JsonOptions);

            var payload = archive.CreateEntry($"payload/{fileName}", CompressionLevel.Fastest);
            using var payloadStream = payload.Open();
            payloadStream.Write(package.Content);
        }

        var result = output.ToArray();
        SyncTransferLimits.EnsurePayloadSize(result.LongLength, "file transfer archive");
        return result;
    }

    private static async Task<RosterSyncImportResult> DecryptRosterArchiveAsync(
        RelayEnvelope envelope,
        byte[]? quickKey,
        string? sessionCode,
        CancellationToken cancellationToken)
    {
        var plaintext = await DecryptArchivePayloadAsync(envelope, quickKey, sessionCode, cancellationToken)
            .ConfigureAwait(false);
        using var input = new MemoryStream(plaintext, writable: false);
        using var archive = new ZipArchive(input, ZipArchiveMode.Read);
        var documentEntry = archive.GetEntry("secrandom-roster-transfer.json")
            ?? throw new InvalidDataException("The transfer archive does not contain roster data.");
        using var documentStream = documentEntry.Open();
        var document = JsonSerializer.Deserialize<RosterTransferDocument>(documentStream, JsonOptions)
            ?? throw new InvalidDataException("The transfer roster data is invalid.");
        if (document.Version != 1)
            throw new InvalidDataException("The transfer roster version is not supported.");
        return new RosterSyncImportResult(document, document.FileName);
    }

    private static async Task<SyncTransferImportResult> DecryptFileArchiveAsync(
        RelayEnvelope envelope,
        byte[]? quickKey,
        string? sessionCode,
        CancellationToken cancellationToken)
    {
        var plaintext = await DecryptArchivePayloadAsync(envelope, quickKey, sessionCode, cancellationToken)
            .ConfigureAwait(false);
        using var input = new MemoryStream(plaintext, writable: false);
        using var archive = new ZipArchive(input, ZipArchiveMode.Read);
        var entries = archive.Entries.Where(entry => !string.IsNullOrEmpty(entry.Name)).ToArray();
        if (entries.Length != 2)
            throw new InvalidDataException("The transfer archive contains unexpected entries.");

        var descriptorEntry = archive.GetEntry("secrandom-data-transfer.json")
            ?? throw new InvalidDataException("The transfer archive does not contain a data manifest.");
        using var descriptorStream = descriptorEntry.Open();
        var descriptor = JsonSerializer.Deserialize<SyncTransferFileDescriptor>(descriptorStream, JsonOptions)
            ?? throw new InvalidDataException("The transfer data manifest is invalid.");
        if (descriptor.Version != 1 || !TryParseContentType(descriptor.ContentType, out var contentType) ||
            contentType == SyncTransferContentType.Roster)
            throw new InvalidDataException("The transfer data type is not supported.");

        var fileName = SanitizeFileName(Path.GetFileName(descriptor.FileName));
        if (!string.Equals(fileName, descriptor.FileName, StringComparison.Ordinal) || string.IsNullOrWhiteSpace(fileName))
            throw new InvalidDataException("The transfer file name is invalid.");
        var payloadEntry = archive.GetEntry($"payload/{fileName}")
            ?? throw new InvalidDataException("The transfer archive does not contain its file payload.");
        SyncTransferLimits.EnsurePayloadSize(payloadEntry.Length, "file transfer payload");
        using var payload = payloadEntry.Open();
        using var content = new MemoryStream();
        CopyWithLimit(payload, content, SyncTransferLimits.MaxPayloadBytes, "file transfer payload");
        return new SyncTransferImportResult(new SyncTransferPackage(contentType, fileName, content.ToArray()));
    }

    private static async Task<byte[]> DecryptArchivePayloadAsync(
        RelayEnvelope envelope,
        byte[]? quickKey,
        string? sessionCode,
        CancellationToken cancellationToken)
    {
        byte[] plaintext;
        if (quickKey is not null)
        {
            plaintext = RelayEnvelopeCrypto.Decrypt(envelope, quickKey);
        }
        else
        {
            if (string.IsNullOrEmpty(sessionCode))
                throw new InvalidDataException("The transfer requires a session code.");
            plaintext = await RelayEnvelopeCrypto.DecryptWithPasswordAsync(
                    envelope, sessionCode, RelaySessionCode.HashBytes(sessionCode), cancellationToken)
                .ConfigureAwait(false);
        }

        SyncTransferLimits.EnsurePayloadSize(plaintext.LongLength, "decrypted transfer");
        return plaintext;
    }

    private static bool TryParseQuickPairing(string value, out string transferId, out byte[] key)
    {
        transferId = string.Empty;
        key = [];
        if (!Uri.TryCreate(value, UriKind.Absolute, out var pairing) || string.IsNullOrWhiteSpace(pairing.Fragment))
            return false;
        var values = System.Web.HttpUtility.ParseQueryString(pairing.Fragment.TrimStart('#'));
        transferId = values["t"] ?? string.Empty;
        if (!Base64Url.TryDecode(values["k"], out key))
            return false;
        var valid = transferId.Length == 24 && key.Length == RelayEnvelopeCrypto.MasterKeySize;
        if (!valid)
        {
            transferId = string.Empty;
            key = [];
        }
        return valid;
    }

    private async Task<RelayEnvelope> DownloadEnvelopeAsync(Uri baseUri, string transferId,
        CancellationToken cancellationToken)
    {
        using var client = httpClientFactory.CreateClient(HttpClientName);
        using var response = await client.GetAsync(
                new Uri(baseUri, $"v1/transfers/{Uri.EscapeDataString(transferId)}"),
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken)
            .ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
        return await ReadEnvelopeAsync(response.Content, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<RelayEnvelope> ReadEnvelopeAsync(HttpContent content, CancellationToken cancellationToken)
    {
        if (content.Headers.ContentLength is { } length)
            SyncTransferLimits.EnsurePayloadSize(length, "sync response");

        var bytes = await ReadWithLimitAsync(content, SyncTransferLimits.MaxPayloadBytes, "sync response", cancellationToken)
            .ConfigureAwait(false);
        var envelope = JsonSerializer.Deserialize<RelayEnvelope>(bytes, JsonOptions)
                       ?? throw new InvalidDataException("The sync relay returned an empty transfer payload.");
        RelayEnvelopeCrypto.ValidateEnvelope(envelope);
        return envelope;
    }

    private static async Task<byte[]> ReadWithLimitAsync(HttpContent content, long maximumLength, string payloadName,
        CancellationToken cancellationToken)
    {
        await using var input = await content.ReadAsStreamAsync(cancellationToken);
        using var output = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (output.Length > maximumLength - read)
                throw new InvalidDataException($"The {payloadName} exceeds the 1 MiB transfer limit.");
            output.Write(buffer, 0, read);
        }
        return output.ToArray();
    }

    private static void CopyWithLimit(Stream input, Stream output, long maximumLength, string payloadName)
    {
        var buffer = new byte[81920];
        int read;
        while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
        {
            if (output.Length > maximumLength - read)
                throw new InvalidDataException($"The {payloadName} exceeds the 1 MiB transfer limit.");
            output.Write(buffer, 0, read);
        }
    }

    private static bool TryParseContentType(string value, out SyncTransferContentType contentType)
    {
        contentType = value switch
        {
            "roster" => SyncTransferContentType.Roster,
            "settings" => SyncTransferContentType.Settings,
            "all-data" => SyncTransferContentType.AllData,
            "text-library" => SyncTransferContentType.TextLibrary,
            _ => default
        };
        return value is "roster" or "settings" or "all-data" or "text-library";
    }

    private static string SanitizeFileName(string value)
    {
        foreach (var invalid in Path.GetInvalidFileNameChars()) value = value.Replace(invalid, '_');
        return value.Trim().TrimEnd('.') is { Length: > 0 } safe ? safe : "roster";
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return;
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        throw new HttpRequestException($"Sync relay returned {(int)response.StatusCode}: {body}");
    }

    private sealed record RelayCreateRequest(
        [property: JsonPropertyName("mode")] string Mode,
        [property: JsonPropertyName("content_type")] string ContentType,
        [property: JsonPropertyName("payloadLength")] long PayloadLength,
        [property: JsonPropertyName("payloadSha256")] string PayloadSha256,
        [property: JsonPropertyName("sessionCodeHash")] string? SessionCodeHash);

    private sealed record RelayCreateResponse(string Id, string UploadToken, DateTimeOffset ExpiresAt);

    private sealed record RelayResolveSessionRequest(
        [property: JsonPropertyName("sessionCodeHash")] string SessionCodeHash);

    private sealed record SyncTransferFileDescriptor(
        [property: JsonPropertyName("version")] int Version,
        [property: JsonPropertyName("content_type")] string ContentType,
        [property: JsonPropertyName("file_name")] string FileName);
}
