using System.Net;
using Microsoft.AspNetCore.DataProtection;
using LutzPath.JobApplicationService.Exceptions;
using LutzPath.JobApplicationService.Interfaces;

namespace LutzPath.JobApplicationService.Clients;

public class UserServiceClient : IUserServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<UserServiceClient> _logger;

    private readonly IDataProtectionProvider? _keys;
    public UserServiceClient(HttpClient httpClient, ILogger<UserServiceClient> logger, IDataProtectionProvider? keys = null)
    {
        _keys = keys;
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<bool> UserExistsAsync(int userId, CancellationToken cancellationToken)
    {
        try
        {
            // Scheduled Sheets imports only need an existence check.
            using var request = new HttpRequestMessage(HttpMethod.Get, $"api/users/{userId}");
            if (_keys != null)
            {
                request.RequestUri = new Uri($"api/users/{userId}/exists", UriKind.Relative);
                var proof = _keys.CreateProtector("LutzPath.UserExists").ToTimeLimitedDataProtector()
                    .Protect(userId.ToString(), TimeSpan.FromMinutes(1));
                request.Headers.Add("X-User-Check", proof);
            }
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }

            if (response.StatusCode != HttpStatusCode.OK)
            {
                throw new HttpRequestException("User Service returned an unexpected response.", null, response.StatusCode);
            }

            return true;
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(exception, "User Service could not validate user {UserId}.", userId);
            throw new ServiceUnavailableException("User Service is unavailable. Please try again later.", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            // A client timeout is different from the caller canceling their request.
            _logger.LogWarning(exception, "User Service timed out.");
            throw new ServiceUnavailableException("User Service did not respond in time. Please try again later.", exception);
        }
    }
}
