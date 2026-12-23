namespace Application.DTOs.ResponseDtos;

public class AuthResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DashboardAccountResponseDto Account { get; set; } = new();
}
