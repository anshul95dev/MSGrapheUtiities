using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GraphUserFetcher
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("=== Graph API User Information Fetcher ===\n");

            // Configure search attribute
            var searchAttribute = ConfigureSearchAttribute();

            // Get user list
            var loginNames = GetUserList(args);

            if (loginNames.Count == 0)
            {
                Console.WriteLine("No users provided. Exiting...");
                return;
            }

            Console.WriteLine($"Processing {loginNames.Count} user(s)...\n");

            try
            {
                // Initialize service
                var graphService = new GraphApiService(searchAttribute);

                // Fetch user data with batch processing
                var users = await graphService.GetUsersByLoginNamesAsync(loginNames);

                // Display results
                DisplayResults(users);

                // Generate SQL
                GenerateSqlStatements(users);

                Console.WriteLine("\nOperation completed successfully!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nError: {ex.Message}");
            }

            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }

        private static SearchAttribute ConfigureSearchAttribute()
        {
            Console.WriteLine("Select the attribute to search users by:");
            Console.WriteLine("1. userPrincipalName (Default - for email addresses)");
            Console.WriteLine("2. mail (Email property)");
            Console.WriteLine("3. onPremisesSamAccountName (for domain\\username format)");
            Console.WriteLine("4. displayName (Display name)");
            Console.Write("\nEnter choice [1-4] (Default: 1): ");

            var choice = Console.ReadLine();

            return choice switch
            {
                "2" => SearchAttribute.Mail,
                "3" => SearchAttribute.OnPremisesSamAccountName,
                "4" => SearchAttribute.DisplayName,
                _ => SearchAttribute.UserPrincipalName
            };
        }

        private static List<string> GetUserList(string[] args)
        {
            string input;

            if (args.Length == 0)
            {
                Console.WriteLine("\nEnter login names (comma-separated):");
                input = Console.ReadLine() ?? string.Empty;
            }
            else
            {
                input = args[0];
            }

            return ParseLoginNames(input);
        }

        private static List<string> ParseLoginNames(string input)
        {
            return input.Split(',', StringSplitOptions.RemoveEmptyEntries)
                       .Select(x => x.Trim())
                       .Where(x => !string.IsNullOrWhiteSpace(x))
                       .ToList();
        }

        private static void DisplayResults(List<UserInfo> users)
        {
            Console.WriteLine("\n=== Fetched User Information ===");
            Console.WriteLine("{0,-30} {1,-30} {2,-40}", "Login Name", "UPN", "Email");
            Console.WriteLine(new string('-', 100));

            foreach (var user in users)
            {
                var statusIcon = user.UserPrincipalName switch
                {
                    "NOT_FOUND" => "[NOT FOUND] ",
                    "ERROR" => "[ERROR] ",
                    _ => ""
                };

                Console.WriteLine("{0,-30} {1,-30} {2,-40}",
                    user.LoginName,
                    statusIcon + user.UserPrincipalName,
                    statusIcon + user.Email);
            }

            var found = users.Count(u => u.UserPrincipalName != "NOT_FOUND" && u.UserPrincipalName != "ERROR");
            Console.WriteLine($"\nSummary: Found {found} out of {users.Count} users");
        }

        private static void GenerateSqlStatements(List<UserInfo> users)
        {
            Console.WriteLine("\n=== SQL Statements ===");

            // Only generate SQL for found users
            var foundUsers = users.Where(u =>
                u.UserPrincipalName != "NOT_FOUND" &&
                u.UserPrincipalName != "ERROR" &&
                !string.IsNullOrEmpty(u.Email)).ToList();

            Console.WriteLine($"\n--- Temp Table with {foundUsers.Count} Users ---");
            Console.WriteLine(GenerateTempTableSql(foundUsers));
        }

        private static string GenerateTempTableSql(List<UserInfo> users)
        {
            var sql = @"-- Create temp table with user data
CREATE TABLE #UserData (
    LoginName NVARCHAR(255),
    UserPrincipalName NVARCHAR(255),
    Email NVARCHAR(255)
);

-- Insert user data
";

            foreach (var user in users)
            {
                sql += $"INSERT INTO #UserData VALUES ('{EscapeSql(user.LoginName)}', '{EscapeSql(user.UserPrincipalName)}', '{EscapeSql(user.Email)}');\n";
            }

            sql += @"
-- Select all records
SELECT * FROM #UserData;

-- Optional: Update your main table
/*
UPDATE abc
SET abc.Email = ud.Email,
    abc.UPN = ud.UserPrincipalName
FROM abc
INNER JOIN #UserData ud ON abc.LoginName = ud.LoginName;
*/
";

            return sql;
        }

        private static string EscapeSql(string input)
        {
            return input?.Replace("'", "''") ?? string.Empty;
        }
    }

    public enum SearchAttribute
    {
        UserPrincipalName,
        Mail,
        OnPremisesSamAccountName,
        DisplayName
    }
}