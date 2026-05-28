using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AutoFileSystem.Shared;

namespace AutoFileSystem.Server.Services
{
    public class UserService
    {
        private readonly string _userConfigPath;
        private ConcurrentDictionary<string, UserAccount> _users = new();

        public UserService()
        {
            _userConfigPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "users.json");
            LoadUsers();
            EnsureDefaultAdmin();
        }

        private void LoadUsers()
        {
            try
            {
                if (File.Exists(_userConfigPath))
                {
                    var json = File.ReadAllText(_userConfigPath);
                    var list = JsonSerializer.Deserialize<List<UserAccount>>(json);
                    if (list != null)
                    {
                        foreach (var u in list)
                        {
                            _users[u.Username] = u;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading users: {ex.Message}");
            }
        }

        private void SaveUsers()
        {
            try
            {
                var json = JsonSerializer.Serialize(_users.Values, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_userConfigPath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving users: {ex.Message}");
            }
        }

        private void EnsureDefaultAdmin()
        {
            if (!_users.ContainsKey("admin"))
            {
                var admin = new UserAccount
                {
                    Username = "admin",
                    PasswordHash = HashPassword("admin123"),
                    Role = "Admin",
                    IsActive = true
                };
                _users["admin"] = admin;
                SaveUsers();
            }
        }

        public static string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(bytes);
            }
        }

        public UserAccount? Authenticate(string username, string password)
        {
            if (_users.TryGetValue(username, out var user))
            {
                if (user.IsActive && user.PasswordHash == HashPassword(password))
                {
                    return user;
                }
            }
            return null;
        }

        public List<UserAccount> GetAllUsers()
        {
            return _users.Values.OrderBy(u => u.Username).ToList();
        }

        public bool CreateUser(string username, string password, string role)
        {
            if (_users.ContainsKey(username)) return false;

            var user = new UserAccount
            {
                Username = username,
                PasswordHash = HashPassword(password),
                Role = role,
                IsActive = true
            };
            _users[username] = user;
            SaveUsers();
            return true;
        }

        public bool UpdatePassword(string username, string newPassword)
        {
            if (_users.TryGetValue(username, out var user))
            {
                user.PasswordHash = HashPassword(newPassword);
                SaveUsers();
                return true;
            }
            return false;
        }

        public bool ToggleUserStatus(string username)
        {
            if (username == "admin") return false; // Cannot disable default admin

            if (_users.TryGetValue(username, out var user))
            {
                user.IsActive = !user.IsActive;
                SaveUsers();
                return true;
            }
            return false;
        }
    }
}
