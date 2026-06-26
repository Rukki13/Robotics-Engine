namespace TruOS.Features.Auth.Core
{
    public sealed class UserAccount
    {
        public string Id;
        public string Email;
        public string PasswordHash;
        public string Salt;
        public UserProfile Profile = new();
    }
}
