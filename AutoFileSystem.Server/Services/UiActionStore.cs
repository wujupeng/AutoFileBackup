using System.Collections.Concurrent;

namespace AutoFileSystem.Server.Services
{
    public class UiActionStore
    {
        private readonly ConcurrentDictionary<string, UiActionState> _states = new();

        public UiActionState Get(string key)
        {
            return _states.GetOrAdd(key, _ => new UiActionState());
        }

        public void Begin(string key)
        {
            var state = Get(key);
            state.IsLoading = true;
            state.ShowSpinner = false;
            state.StartedAt = DateTime.UtcNow;
            state.LastError = "";
            state.LastSuccess = "";
        }

        public void MarkSpinner(string key)
        {
            var state = Get(key);
            if (state.IsLoading) state.ShowSpinner = true;
        }

        public void End(string key)
        {
            var state = Get(key);
            state.IsLoading = false;
            state.ShowSpinner = false;
            state.StartedAt = null;
        }
    }

    public class UiActionState
    {
        public bool IsLoading { get; set; }
        public bool ShowSpinner { get; set; }
        public DateTime? StartedAt { get; set; }
        public string LastError { get; set; } = "";
        public string LastSuccess { get; set; } = "";
    }
}
