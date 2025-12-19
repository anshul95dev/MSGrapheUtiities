using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Identity.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

namespace GraphUserFetcher
{
    public class GraphApiService
    {
        private readonly string _clientId;
        private readonly string _tenantId;
        private readonly string _clientSecret;
        private readonly SearchAttribute _searchAttribute;
        private const int BatchSize = 15; // Process 15 users in each batch loop

        public GraphApiService(SearchAttribute searchAttribute)
        {
            _tenantId = Environment.GetEnvironmentVariable("GRAPH_TENANT_ID") ?? "";
            _clientId = Environment.GetEnvironmentVariable("GRAPH_CLIENT_ID") ?? "";
            _clientSecret = Environment.GetEnvironmentVariable("GRAPH_CLIENT_SECRET") ?? "";
            _searchAttribute = searchAttribute;
        }

        public async Task<List<UserInfo>> GetUsersByLoginNamesAsync(List<string> loginNames)
        {
            var graphClient = GetAuthenticatedClient();
            var results = new List<UserInfo>();

            int totalUsers = loginNames.Count;
            int totalBatches = (int)Math.Ceiling(totalUsers / (double)BatchSize);

            Console.WriteLine($"Processing {totalUsers} users in {totalBatches} batches of {BatchSize}...\n");

            for (int batchIndex = 0; batchIndex < totalBatches; batchIndex++)
            {
                int startIndex = batchIndex * BatchSize;
                int count = Math.Min(BatchSize, totalUsers - startIndex);
                var batchUsers = loginNames.Skip(startIndex).Take(count).ToList();

                Console.WriteLine($"Processing batch {batchIndex + 1}/{totalBatches} ({batchUsers.Count} users)...");

                // Process current batch
                var batchResults = await ProcessUserBatchAsync(graphClient, batchUsers);
                results.AddRange(batchResults);

                // Small delay to avoid throttling (optional)
                if (batchIndex < totalBatches - 1)
                {
                    await Task.Delay(200); // 200ms delay between batches
                }
            }

            return results;
        }

        private async Task<List<UserInfo>> ProcessUserBatchAsync(GraphServiceClient graphClient, List<string> loginNames)
        {
            var batchResults = new List<UserInfo>();

            foreach (var loginName in loginNames)
            {
                try
                {
                    var user = await FindUserAsync(graphClient, loginName);

                    if (user != null)
                    {
                        batchResults.Add(new UserInfo(loginName)
                        {
                            UserPrincipalName = user.UserPrincipalName ?? string.Empty,
                            Email = user.Mail ?? user.UserPrincipalName ?? string.Empty
                        });

                        Console.WriteLine($"  ✓ Found: {loginName} -> {user.UserPrincipalName}");
                    }
                    else
                    {
                        batchResults.Add(new UserInfo(loginName)
                        {
                            UserPrincipalName = "NOT_FOUND",
                            Email = "NOT_FOUND"
                        });

                        Console.WriteLine($"  ✗ Not found: {loginName}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  ✗ Error for '{loginName}': {ex.Message}");
                    batchResults.Add(new UserInfo(loginName)
                    {
                        UserPrincipalName = "ERROR",
                        Email = "ERROR"
                    });
                }
            }

            return batchResults;
        }

        private GraphServiceClient GetAuthenticatedClient()
        {
            var confidentialClient = ConfidentialClientApplicationBuilder
                .Create(_clientId)
                .WithTenantId(_tenantId)
                .WithClientSecret(_clientSecret)
                .Build();

            var scopes = new[] { "https://graph.microsoft.com/.default" };
            var authProvider = new ClientCredentialProvider(confidentialClient, scopes);
            return new GraphServiceClient(authProvider);
        }

        private async Task<User?> FindUserAsync(GraphServiceClient graphClient, string loginName)
        {
            try
            {
                var filterValue = EscapeFilterValue(loginName);
                string filter;

                // Build filter based on selected attribute
                switch (_searchAttribute)
                {
                    case SearchAttribute.Mail:
                        filter = $"mail eq '{filterValue}'";
                        break;
                    case SearchAttribute.OnPremisesSamAccountName:
                        filter = $"onPremisesSamAccountName eq '{filterValue}'";
                        break;
                    case SearchAttribute.DisplayName:
                        filter = $"displayName eq '{filterValue}'";
                        break;
                    default: // UserPrincipalName
                        filter = $"userPrincipalName eq '{filterValue}'";
                        break;
                }

                var response = await graphClient.Users
                    .GetAsync(requestConfiguration =>
                    {
                        requestConfiguration.QueryParameters.Filter = filter;
                        requestConfiguration.QueryParameters.Select = new[] { "id", "userPrincipalName", "mail" };
                        requestConfiguration.QueryParameters.Top = 1;
                    });

                return response?.Value?.FirstOrDefault();
            }
            catch (ServiceException ex)
            {
                // Check if it's a 404 Not Found error
                if (ex.Message.Contains("404") ||
                    ex.Message.Contains("NotFound") ||
                    ex.Message.Contains("ResourceNotFound"))
                {
                    // User not found - this is expected for some queries
                    return null;
                }

                // For other errors, re-throw
                Console.WriteLine($"  Graph API Error for '{loginName}': {ex.Message}");
                throw;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  Graph API Error for '{loginName}': {ex.Message}");
                return null;
            }
        }

        private string EscapeFilterValue(string value)
        {
            return value?.Replace("'", "''") ?? string.Empty;
        }
    }
}