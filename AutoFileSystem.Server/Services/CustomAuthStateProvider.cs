using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace AutoFileSystem.Server.Services
{
    public class CustomAuthStateProvider : AuthenticationStateProvider
    {
        private AuthenticationState _anonymous = new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));

        public override Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            // In a real SignalR scenario, we might need to pass the cookie manually or use a token.
            // For Blazor Server, the HttpContext is available during initial circuit establishment.
            // But if it's lost, we default to anonymous.
            return Task.FromResult(_anonymous);
        }

        public void SetUser(ClaimsPrincipal user)
        {
            var authState = Task.FromResult(new AuthenticationState(user));
            NotifyAuthenticationStateChanged(authState);
        }
    }
}