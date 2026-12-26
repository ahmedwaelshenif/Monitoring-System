namespace Application.Interfaces.Services
{
    public interface IFrigateConfigGenerator
    {
        Task<string> GenerateYamlAsync(CancellationToken cancellationToken = default);
        Task<string> WriteConfigFileAsync(CancellationToken cancellationToken = default);
    }
}
