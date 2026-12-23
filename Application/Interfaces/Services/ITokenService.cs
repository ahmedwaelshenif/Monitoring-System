using Domain.Entities;

namespace Application.Interfaces.Services;

public interface ITokenService
{
    (string Token, DateTime ExpiresAtUtc) CreateAccessToken(DashboardAccount account, IList<string> roles);
}
