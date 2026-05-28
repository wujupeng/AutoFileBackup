using System;
using System.IO;
using Xunit;

namespace AutoFileSystem.Server.Tests
{
    public class StaticAssetTests
    {
        [Fact]
        public void AppRazor_ShouldReferenceBootstrapAssets()
        {
            var repoRoot = FindRepoRoot();
            var appRazorPath = Path.Combine(repoRoot, "AutoFileSystem.Server", "Components", "App.razor");
            var content = File.ReadAllText(appRazorPath);

            Assert.Contains("bootstrap.min.css", content);
            Assert.Contains("bootstrap.bundle.min.js", content);
            Assert.Contains("?v=@assetVersion", content);
            Assert.Contains("onerror=", content);
        }

        private static string FindRepoRoot()
        {
            var current = new DirectoryInfo(AppContext.BaseDirectory);
            while (current != null)
            {
                var serverPath = Path.Combine(current.FullName, "AutoFileSystem.Server");
                if (Directory.Exists(serverPath))
                {
                    return current.FullName;
                }

                current = current.Parent;
            }

            throw new DirectoryNotFoundException("AutoFileSystem.Server directory not found.");
        }
    }
}
