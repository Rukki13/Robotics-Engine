namespace TruOS.Features.Auth.Core
{
    /// <summary>Editable profile captured at registration (Figma "Profile" screen).</summary>
    public sealed class UserProfile
    {
        public string UserName;
        public string Email;
        public string CompanyName;
        public string BusinessType;
        public string Street;
        public string City;
        public string Postcode;
        public string Country;
        public string Phone;
        public string WebUrl;
        public string AvatarPath;
    }
}
