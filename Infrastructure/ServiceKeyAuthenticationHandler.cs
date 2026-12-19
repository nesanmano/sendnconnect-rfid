using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace CardManagement.Api.Infrastructure;

/// <summary>
/// Lets the JUJU server look up a badge without a user login. The key is only accepted on endpoints that name this
/// scheme; everything else (wallets, card holders...) still needs a Zitadel token. With no key configured, it is off.
/// </summary>
public sealed class ServiceKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "ServiceKey";
    public const string KeySetting = "BadgeLookup:ServiceKey";
    public const string KeyHeader = "X-Service-Key";
    public const string OrgHeader = "X-Org-Id";

    private readonly IConfiguration _configuration;

    public ServiceKeyAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
        UrlEncoder encoder, IConfiguration configuration) : base(options, logger, encoder)
    {
        _configuration = configuration;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var sent = Request.Headers[KeyHeader].ToString();
        if (sent.Length == 0) return Task.FromResult(AuthenticateResult.NoResult());

        var expected = _configuration[KeySetting];
        if (string.IsNullOrWhiteSpace(expected) || !CryptographicOperations.FixedTimeEquals(Hash(sent), Hash(expected)))
            return Task.FromResult(AuthenticateResult.Fail("Invalid service key."));

        var orgId = Request.Headers[OrgHeader].ToString();
        if (string.IsNullOrWhiteSpace(orgId))
            return Task.FromResult(AuthenticateResult.Fail($"Missing {OrgHeader} header."));

        var identity = new ClaimsIdentity([new Claim("sub", "juju-server"), new Claim("org_id", orgId)], SchemeName);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value.Trim()));
}
