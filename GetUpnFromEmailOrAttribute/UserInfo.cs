namespace GraphUserFetcher
{
    public class UserInfo
    {
        public string LoginName { get; set; }
        public string UserPrincipalName { get; set; }
        public string Email { get; set; }

        public UserInfo(string loginName)
        {
            LoginName = loginName;
            UserPrincipalName = string.Empty;
            Email = string.Empty;
        }
    }
}