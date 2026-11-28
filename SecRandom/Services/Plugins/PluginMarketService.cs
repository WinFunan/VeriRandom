using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Avalonia.Platform;
using Microsoft.Extensions.Logging;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using SecRandom.Core;
using SecRandom.PluginSdk;
using SecRandom.Shared;
using SecRandom.Shared.Models.Plugins;
using SR = SecRandom.Langs.SettingsPages.Plugins.Overview.Resources;

namespace SecRandom.Services.Plugins;

/// <summary>
///     Result of resolving a market install together with its dependency closure.
/// </summary>
public sealed record PluginMarketInstallPlan(
    IReadOnlyList<PluginCatalogEntry> Entries,
    bool HasDependencies)
{
    public PluginCatalogEntry Target => Entries[^1];
}

/// <summary>
///     Client for the signed SecRandom plugin market. The index is Ed25519-signed as a whole (including
///     each entry's SHA-256). Downloads go through this fork's file proxy first (it forwards the plugin index
///     repository and plugin release assets) and fall back to GitHub; every package is SHA-256-verified before
///     it is staged. Dependencies are resolved in topological order.
/// </summary>
public sealed class PluginMarketService(
    ILogger<PluginMarketService> logger,
    HttpClient httpClient,
    IPluginManager pluginManager)
{
    public const string IndexReleaseTag = "generated";
    private const string IndexRepository = "SECTL/SecRandom-PluginIndex";
    private const string IndexFileName = "index.json";
    private const string SignatureFileName = "index.json.sig";
    private const int MaxIndexBytes = 4 * 1024 * 1024;
    private const int MaxSignatureBytes = 64;
    private const int MaxPackageBytes = 64 * 1024 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public IReadOnlyList<PluginCatalogEntry> Entries { get; private set; } = [];

    public bool IsBusy { get; private set; }

    /// <summary>
    ///     Refreshes the market index. Fetches mirror-first with a GitHub fallback, verifies the Ed25519
    ///     signature over the raw index bytes, then replaces <see cref="Entries"/>.
    /// </summary>
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        IsBusy = true;
        try
        {
            var (indexBytes, signatureBytes) = await DownloadIndexAsync(cancellationToken).ConfigureAwait(false);
            VerifyIndexSignature(indexBytes, signatureBytes);

            var document = JsonSerializer.Deserialize<PluginIndexDocument>(indexBytes, JsonOptions)
                           ?? throw new InvalidDataException(SR.M_IndexInvalid);
            if (document.SchemaVersion != 1
                || !string.Equals(document.Product, "SecRandom", StringComparison.Ordinal)
                || document.Plugins is null)
                throw new InvalidDataException(SR.M_IndexInvalid);

            Entries = document.Plugins
                .Where(entry => !string.IsNullOrWhiteSpace(entry.Id))
                .GroupBy(entry => entry.Id, StringComparer.Ordinal)
                .Select(group => group.First())
                .ToArray();
            logger.LogInformation("Plugin market refreshed: {Count} entries.", Entries.Count);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to refresh the plugin market index.");
            throw;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    ///     Resolves the target entry together with its required dependency closure in install order
    ///     (dependencies first, target last). Throws on a missing or cyclic required dependency.
    /// </summary>
    public PluginMarketInstallPlan ResolveInstallPlan(PluginCatalogEntry target)
    {
        ArgumentNullException.ThrowIfNull(target);

        var byId = Entries.ToDictionary(entry => entry.Id, StringComparer.OrdinalIgnoreCase);
        var ordered = new List<PluginCatalogEntry>();
        var visiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        Visit(target);

        return new PluginMarketInstallPlan(ordered, ordered.Count > 1);

        void Visit(PluginCatalogEntry entry)
        {
            if (visited.Contains(entry.Id))
                return;
            if (!visiting.Add(entry.Id))
                throw new InvalidDataException(string.Format(SR.M_DependencyCycle, entry.Id));

            foreach (var dependency in entry.Dependencies)
            {
                if (!dependency.Required)
                    continue;
                if (!byId.TryGetValue(dependency.Id, out var dependencyEntry))
                    throw new InvalidDataException(string.Format(SR.M_DependencyMissing, dependency.Id, entry.Id));
                Visit(dependencyEntry);
            }

            visiting.Remove(entry.Id);
            visited.Add(entry.Id);
            ordered.Add(entry);
        }
    }

    /// <summary>
    ///     Downloads every entry in the plan, verifies its SHA-256, and stages it. Packages are processed
    ///     in dependency order so a failed dependency never leaves a partial target install.
    /// </summary>
    public async Task InstallAsync(PluginMarketInstallPlan plan, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);

        foreach (var entry in plan.Entries)
        {
            var packagePath = await DownloadPackageAsync(entry, cancellationToken).ConfigureAwait(false);
            try
            {
                VerifyPackageHash(packagePath, entry.Sha256);
                pluginManager.StagePackage(packagePath);
                logger.LogInformation("Staged plugin {PluginId} {Version}.", entry.Id, entry.Version);
            }
            finally
            {
                if (File.Exists(packagePath))
                    File.Delete(packagePath);
            }
        }
    }

    /// <summary>
    ///     True when the entry's apiVersion major is not below the host major and its minimum host
    ///     version is not above <paramref name="currentVersion" />. Pass the application version
    ///     (<see cref="GlobalConstants.Version" />), never just its major: a value that cannot be
    ///     parsed silently skips the minimum-host check.
    /// </summary>
    public static bool IsCompatible(PluginCatalogEntry entry, string currentVersion)
    {
        if (!Version.TryParse(entry.ApiVersion, out var apiVersion)
            || apiVersion.Major < PluginApiVersions.Current.Major)
            return false;

        if (!string.IsNullOrWhiteSpace(entry.MinimumHostVersion)
            && TryParseHostVersion(entry.MinimumHostVersion, out var minimumHost)
            && TryParseHostVersion(currentVersion, out var current)
            && minimumHost > current)
            return false;

        return true;
    }

    /// <summary>
    ///     Parses an application version string. The raw <see cref="GlobalConstants.Version" /> keeps a
    ///     SemVer pre-release/build suffix (<c>v3.0.0-beta.1</c>) that <see cref="Version" /> rejects, so
    ///     the numeric core is compared instead; that keeps a pre-release host gating its market on the
    ///     same scale as the released versions advertised in plugin metadata.
    /// </summary>
    private static bool TryParseHostVersion(string text, out Version version)
    {
        var normalized = text.Trim().TrimStart('v', 'V');
        var metadataIndex = normalized.IndexOfAny(['-', '+']);
        if (metadataIndex >= 0)
            normalized = normalized[..metadataIndex];
        return Version.TryParse(normalized, out version!);
    }

    private async Task<(byte[] Index, byte[] Signature)> DownloadIndexAsync(CancellationToken cancellationToken)
    {
        var indexBytes = await DownloadAsync(
            $"{IndexRepository}/releases/download/{IndexReleaseTag}/{IndexFileName}",
            MaxIndexBytes, cancellationToken).ConfigureAwait(false);
        var signatureBytes = await DownloadAsync(
            $"{IndexRepository}/releases/download/{IndexReleaseTag}/{SignatureFileName}",
            MaxSignatureBytes, cancellationToken).ConfigureAwait(false);
        return (indexBytes, signatureBytes);
    }

    private async Task<byte[]> DownloadAsync(string resource, int maxBytes, CancellationToken cancellationToken)
    {
        var direct = ResolveGitHubUri(resource);

        // 自建文件代理已放行插件索引仓库与各插件仓库的发布资产，因此先走代理、失败再回退 GitHub。
        // 代理不属于 SECTL 的服务，联网总开关（SectlTrafficPolicy）不约束这条通道；索引的 Ed25519
        // 签名与每个包的 SHA-256 仍是真正的信任边界，代理只改变传输路径。
        var proxy = TryGetProxyUri(direct);
        if (proxy is not null)
        {
            try
            {
                return await SecRandom.Services.Updates.BoundedContentReader
                    .GetAsync(httpClient, proxy, maxBytes, cancellationToken).ConfigureAwait(false);
            }
            catch (HttpRequestException)
            {
                // 代理不可用、仓库未放行或资产缺失：直连 GitHub 才是权威来源。
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // 单次请求超时：留给直连 GitHub 一次机会。
            }
        }

        return await SecRandom.Services.Updates.BoundedContentReader
            .GetAsync(httpClient, direct, maxBytes, cancellationToken).ConfigureAwait(false);
    }

    private static Uri ResolveGitHubUri(string resource) =>
        resource.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
        || resource.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? new Uri(resource)
            : new Uri($"https://github.com/{resource}");

    /// <summary>
    ///     把 GitHub 下载地址映射到自建文件代理。只映射 GitHub 的下载形态：
    ///     <c>github.com/&lt;owner&gt;/&lt;repo&gt;/releases/download/...</c> 原样作为路径，
    ///     <c>raw.githubusercontent.com/&lt;owner&gt;/&lt;repo&gt;/&lt;ref&gt;/&lt;path&gt;</c> 改写为
    ///     <c>&lt;owner&gt;/&lt;repo&gt;/raw/&lt;ref&gt;/&lt;path&gt;</c>；其它主机保持直连。
    /// </summary>
    internal static Uri? TryGetProxyUri(Uri source)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (string.IsNullOrWhiteSpace(GlobalConstants.GitHubFileProxyBaseUrl))
            return null;

        var proxyBase = new Uri(GlobalConstants.GitHubFileProxyBaseUrl.TrimEnd('/') + "/");
        if (string.Equals(source.Host, proxyBase.Host, StringComparison.OrdinalIgnoreCase))
            return null;

        string relative;
        if (string.Equals(source.Host, "github.com", StringComparison.OrdinalIgnoreCase))
        {
            relative = source.AbsolutePath.TrimStart('/');
        }
        else if (string.Equals(source.Host, "raw.githubusercontent.com", StringComparison.OrdinalIgnoreCase))
        {
            var segments = source.AbsolutePath.TrimStart('/').Split('/', 4);
            if (segments.Length < 4)
                return null;
            relative = $"{segments[0]}/{segments[1]}/raw/{segments[2]}/{segments[3]}";
        }
        else
        {
            return null;
        }

        if (relative.Length == 0 || !relative.Contains('/'))
            return null;

        return new Uri(proxyBase, relative + source.Query);
    }

    private async Task<string> DownloadPackageAsync(PluginCatalogEntry entry, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(entry.DownloadUrl))
            throw new InvalidDataException(string.Format(SR.M_DownloadUrlMissing, entry.Id));

        var bytes = await DownloadAsync(entry.DownloadUrl, MaxPackageBytes, cancellationToken).ConfigureAwait(false);

        var tempDirectory = Path.Combine(Path.GetTempPath(), "SecRandomPluginMarket");
        Directory.CreateDirectory(tempDirectory);
        var packagePath = Path.Combine(tempDirectory, $"{entry.Id}-{Guid.NewGuid():N}.srpx");
        await File.WriteAllBytesAsync(packagePath, bytes, cancellationToken).ConfigureAwait(false);
        return packagePath;
    }

    private static void VerifyPackageHash(string packagePath, string expectedSha256)
    {
        if (string.IsNullOrWhiteSpace(expectedSha256))
            throw new InvalidDataException("The plugin market entry does not provide a SHA-256.");

        using var stream = File.OpenRead(packagePath);
        var hash = Convert.ToHexString(SHA256.HashData(stream));
        if (!string.Equals(hash, expectedSha256, StringComparison.OrdinalIgnoreCase))
            throw new CryptographicException(string.Format(SR.M_PackageHashMismatch, expectedSha256, hash));
    }

    private static void VerifyIndexSignature(byte[] indexBytes, byte[] signatureBytes)
    {
        var publicKey = ReadEmbeddedPublicKey();
        var signer = new Ed25519Signer();
        signer.Init(false, new Ed25519PublicKeyParameters(publicKey, 0));
        signer.BlockUpdate(indexBytes, 0, indexBytes.Length);
        if (!signer.VerifySignature(signatureBytes))
            throw new CryptographicException(SR.M_IndexSignatureInvalid);
    }

    private static byte[] ReadEmbeddedPublicKey()
    {
        using var stream = AssetLoader.Open(new Uri("avares://SecRandom/Assets/Plugins/plugin-market-public-key.txt"));
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var key = Convert.FromBase64String(reader.ReadToEnd().Trim());
        if (key.Length != Ed25519PublicKeyParameters.KeySize || key.All(static value => value == 0))
            throw new CryptographicException(SR.M_PublicKeyInvalid);
        return key;
    }
}
