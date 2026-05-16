using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace MoneySmart.Web.Services;

public class ApiClient
{
    private readonly HttpClient _httpClient;
    private string? _accessToken;

    public ApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
        // TODO: pull base URL from config
        _httpClient.BaseAddress = new Uri("http://localhost:5100");
    }

    public bool IsAuthenticated => !string.IsNullOrEmpty(_accessToken);
    public string? AccessToken => _accessToken;

    public void SetTokens(string accessToken, string refreshToken)
    {
        _accessToken = accessToken;
        // storing refresh token for later — not using it yet
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    }

    public void ClearTokens()
    {
        _accessToken = null;
        _httpClient.DefaultRequestHeaders.Authorization = null;
    }

    public async Task<T?> GetAsync<T>(string url) =>
        await SendAsync<T>(_httpClient.GetAsync(url));

    public async Task<TResponse?> PostAsync<TRequest, TResponse>(string url, TRequest data) =>
        await SendAsync<TResponse>(_httpClient.PostAsJsonAsync(url, data));

    public async Task<TResponse?> PutAsync<TRequest, TResponse>(string url, TRequest data) =>
        await SendAsync<TResponse>(_httpClient.PutAsJsonAsync(url, data));

    public async Task DeleteAsync(string url)
    {
        var response = await _httpClient.DeleteAsync(url);
        response.EnsureSuccessStatusCode();
    }

    public async Task<HttpResponseMessage> PostRawAsync<T>(string url, T data) =>
        await _httpClient.PostAsJsonAsync(url, data);

    private static async Task<T?> SendAsync<T>(Task<HttpResponseMessage> requestTask)
    {
        var response = await requestTask;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>();
    }
}
