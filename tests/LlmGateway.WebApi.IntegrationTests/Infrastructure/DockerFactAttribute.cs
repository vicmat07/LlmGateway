namespace LlmGateway.WebApi.IntegrationTests.Infrastructure;

/// <summary>A fact that is skipped when no Docker daemon is reachable (Testcontainers needs one).</summary>
public sealed class DockerFactAttribute : FactAttribute
{
    private static readonly Lazy<bool> IsDockerAvailable = new(() =>
    {
        if (Environment.GetEnvironmentVariable("DOCKER_HOST") is { Length: > 0 })
        {
            return true;
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string[] sockets = ["/var/run/docker.sock", Path.Combine(home, ".docker", "run", "docker.sock")];
        return OperatingSystem.IsWindows() || sockets.Any(File.Exists);
    });

    public DockerFactAttribute()
    {
        if (!IsDockerAvailable.Value)
        {
            Skip = "Docker is not available.";
        }
    }
}
