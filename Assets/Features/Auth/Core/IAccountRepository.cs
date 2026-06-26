using System.Collections.Generic;

namespace TruOS.Features.Auth.Core
{
    /// <summary>Persistence seam for accounts. Implemented in-memory (tests) and as a JSON file (runtime).</summary>
    public interface IAccountRepository
    {
        IReadOnlyList<UserAccount> LoadAll();
        void SaveAll(IReadOnlyList<UserAccount> accounts);
    }
}
