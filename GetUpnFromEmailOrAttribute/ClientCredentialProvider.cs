using Microsoft.Graph;
using Microsoft.Identity.Client;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Abstractions;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace GraphUserFetcher
{
    public class ClientCredentialProvider : IAuthenticationProvider
    {
        private readonly IConfidentialClientApplication _msalClient;
        private readonly string[] _scopes;

        public ClientCredentialProvider(IConfidentialClientApplication msalClient, string[] scopes)
        {
            _msalClient = msalClient;
            _scopes = scopes;
        }

        public async Task AuthenticateRequestAsync(HttpRequestMessage request)
        {
            var token = await GetTokenAsync();
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        public async Task AuthenticateRequestAsync(RequestInformation request,
            Dictionary<string, object>? additionalAuthenticationContext = null,
            CancellationToken cancellationToken = default)
        {
            var token = await GetTokenAsync();
            request.Headers.Add("Authorization", $"Bearer {token}");
        }

        public async Task<string> GetTokenAsync()
        {
            var result = await _msalClient
                .AcquireTokenForClient(_scopes)
                .ExecuteAsync();
            return result.AccessToken;
        }
    }
}