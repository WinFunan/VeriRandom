namespace SecRandom.Services.RosterTransfer;

/// <summary>Compile-time defaults for the self-hosted sync relay.</summary>
public static class SyncRelayDefaults
{
    /// <summary>
    ///     Deployment address of the self-hosted relay. Empty until a deployment exists: an unconfigured build
    ///     disables the quick-QR and session-code transports and keeps the offline QR path available, instead of
    ///     silently pointing at somebody else's server.
    /// </summary>
    public const string DefaultBaseUrl = "";
}

/// <summary>
///     Validation and normalization for the relay base address.
/// </summary>
/// <remarks>
///     <para>
///         Unlike the SECTL sync service this address belongs to whoever runs the classroom, so the rules are the
///         same ones the control-plane address uses: <c>https</c> everywhere, plaintext <c>http</c> only to
///         loopback, no user info, no query and no fragment (those either leak into access logs or are simply not
///         part of a base address).
///     </para>
///     <para>
///         A path prefix is allowed because self-hosted deployments commonly sit behind a reverse proxy; only the
///         trailing slash is removed, so request paths are appended without producing <c>//v1/...</c>.
///     </para>
/// </remarks>
public static class SyncRelayEndpointPolicy
{
    public static bool TryValidate(string? endpoint, out string? normalized, out string? error)
    {
        normalized = null;
        error = null;

        if (string.IsNullOrWhiteSpace(endpoint))
        {
            error = "empty_endpoint";
            return false;
        }

        if (!Uri.TryCreate(endpoint.Trim(), UriKind.Absolute, out var parsed)
            || string.IsNullOrEmpty(parsed.Host))
        {
            error = "invalid_endpoint";
            return false;
        }

        if (!string.IsNullOrEmpty(parsed.UserInfo)
            || !string.IsNullOrEmpty(parsed.Query)
            || !string.IsNullOrEmpty(parsed.Fragment))
        {
            error = "endpoint_must_not_carry_credentials";
            return false;
        }

        switch (parsed.Scheme)
        {
            case "https":
                break;

            case "http" when IsLoopback(parsed.Host):
                break;

            case "http":
                error = "plaintext_endpoint_requires_loopback";
                return false;

            default:
                error = "unsupported_endpoint_scheme";
                return false;
        }

        normalized = parsed.GetLeftPart(UriPartial.Path).TrimEnd('/');
        if (string.IsNullOrWhiteSpace(normalized))
        {
            error = "invalid_endpoint";
            return false;
        }

        return true;
    }

    private static bool IsLoopback(string host) =>
        string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
        || string.Equals(host, "127.0.0.1", StringComparison.Ordinal)
        || string.Equals(host, "[::1]", StringComparison.OrdinalIgnoreCase)
        || string.Equals(host, "::1", StringComparison.Ordinal);
}
