using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using TruOS.Features.Auth.Core;
using UnityEngine;

namespace TruOS.Features.Auth
{
    /// <summary>Persists accounts as JSON under Application.persistentDataPath/auth/accounts.json.</summary>
    public sealed class FileAccountRepository : IAccountRepository
    {
        private readonly string _path;

        public FileAccountRepository()
        {
            string dir = Path.Combine(Application.persistentDataPath, "auth");
            Directory.CreateDirectory(dir);
            _path = Path.Combine(dir, "accounts.json");
        }

        public IReadOnlyList<UserAccount> LoadAll()
        {
            if (!File.Exists(_path)) return new List<UserAccount>();
            string json = File.ReadAllText(_path);
            return JsonConvert.DeserializeObject<List<UserAccount>>(json) ?? new List<UserAccount>();
        }

        public void SaveAll(IReadOnlyList<UserAccount> accounts)
        {
            string json = JsonConvert.SerializeObject(accounts, Formatting.Indented);
            File.WriteAllText(_path, json);
        }
    }
}
