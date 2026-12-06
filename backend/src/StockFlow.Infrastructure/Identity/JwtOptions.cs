namespace StockFlow.Infrastructure.Identity;

public class JwtOptions
{
    public string Issuer { get; set; } = "StockFlow.Api";
    public string Audience { get; set; } = "StockFlow.Client";

    // Required. Never commit it: use user-secrets locally and an
    // environment variable (Jwt__SigningKey) in production.
    public string SigningKey { get; set; } = string.Empty;

    // 60 until refresh tokens exist (5.2), then 15.
    public int AccessTokenMinutes { get; set; } = 60;
}
