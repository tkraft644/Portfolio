using Microsoft.Extensions.Diagnostics.HealthChecks;
using Portfolio.Services;

namespace Portfolio.Observability;

public sealed class CvPdfHealthCheck : IHealthCheck
{
    private readonly IWebHostEnvironment _env;

    public CvPdfHealthCheck(IWebHostEnvironment env)
    {
        _env = env;
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var allPresent = File.Exists(CvFiles.PathFor(_env.WebRootPath, english: true))
            && File.Exists(CvFiles.PathFor(_env.WebRootPath, english: false));

        return Task.FromResult(
            allPresent
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Degraded("CV PDF is missing."));
    }
}
