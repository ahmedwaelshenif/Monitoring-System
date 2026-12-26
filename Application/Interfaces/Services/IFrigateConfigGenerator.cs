namespace Application.Interfaces.Services
{
    public interface IFrigateConfigGenerator
    {
        Task<string> GenerateYamlAsync(CancellationToken cancellationToken = default);
        Task<string> WriteConfigFileAsync(CancellationToken cancellationToken = default);
        Task<bool> RestartFrigateAsync(CancellationToken cancellationToken = default);
        Task<(string ConfigPath, bool RestartTriggered)> SyncAndRestartAsync(CancellationToken cancellationToken = default);
    }
}
