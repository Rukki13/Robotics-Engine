namespace TruOpcuaNet21
{

    namespace Authentication
    {
        internal class PasswordConnection : AuthenticationSettings
        {
            internal readonly string user;
            internal readonly string password;

            public PasswordConnection(string password, string user)
            {
                this.user = user;
                this.password = password;
            }
        }
    }
}
