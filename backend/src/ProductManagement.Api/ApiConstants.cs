namespace ProductManagement.Api;

internal static class ApiConstants
{
    public const string CorsPolicyName = "FrontendPolicy";
    public const string HealthEndpointPath = "/health";
    public const string AllowedOriginsConfigSection = "Cors:AllowedOrigins";
    public const string DefaultFrontendOrigin = "http://localhost:4200";
}
