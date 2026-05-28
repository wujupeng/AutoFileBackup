using Xunit;
using AutoFileSystem.Server.Services;
using System.IO;

namespace AutoFileSystem.Server.Tests
{
    public class UserServiceTests
    {
        private static UserService CreateService()
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "users.json");
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            return new UserService();
        }

        [Fact]
        public void CreateUser_CreatesAndAuthenticates()
        {
            var service = CreateService();
            var created = service.CreateUser("alice", "pass123", "User");
            Assert.True(created);
            var user = service.Authenticate("alice", "pass123");
            Assert.NotNull(user);
        }

        [Fact]
        public void CreateUser_DuplicateReturnsFalse()
        {
            var service = CreateService();
            Assert.True(service.CreateUser("bob", "pass123", "User"));
            Assert.False(service.CreateUser("bob", "pass456", "Admin"));
        }

        [Fact]
        public void UpdatePassword_ChangesHash()
        {
            var service = CreateService();
            Assert.True(service.CreateUser("charlie", "oldpass", "User"));
            Assert.True(service.UpdatePassword("charlie", "newpass"));
            Assert.Null(service.Authenticate("charlie", "oldpass"));
            Assert.NotNull(service.Authenticate("charlie", "newpass"));
        }

        [Fact]
        public void ToggleUserStatus_DisablesAndEnables()
        {
            var service = CreateService();
            Assert.True(service.CreateUser("david", "pass123", "User"));
            Assert.True(service.ToggleUserStatus("david"));
            Assert.Null(service.Authenticate("david", "pass123"));
            Assert.True(service.ToggleUserStatus("david"));
            Assert.NotNull(service.Authenticate("david", "pass123"));
        }

        [Fact]
        public void ToggleUserStatus_AdminReturnsFalse()
        {
            var service = CreateService();
            Assert.False(service.ToggleUserStatus("admin"));
        }
    }
}
