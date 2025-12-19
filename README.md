# Graph User Fetcher

A C# console application to fetch user information from Microsoft Graph API and generate SQL statements.

## Features
- Fetch user details (UPN, Email) from Microsoft Graph
- Process users in batches of 15
- Generate SQL temp table statements
- Configurable search attributes

## Setup
1. Clone the repository
2. Set environment variables:
   ```bash
   setx GRAPH_CLIENT_ID "your-client-id"
   setx GRAPH_TENANT_ID "your-tenant-id"
   setx GRAPH_CLIENT_SECRET "your-client-secret"
