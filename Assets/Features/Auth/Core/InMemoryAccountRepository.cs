using System.Collections.Generic;

namespace TruOS.Features.Auth.Core
{
    public sealed class InMemoryAccountRepository : IAccountRepository
    {
        private List<UserAccount> _accounts = new();
        public IReadOnlyList<UserAccount> LoadAll() => _accounts;
        public void SaveAll(IReadOnlyList<UserAccount> accounts) => _accounts = new List<UserAccount>(accounts);
    }
}
