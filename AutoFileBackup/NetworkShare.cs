using System;
using System.Runtime.InteropServices;
using System.ComponentModel;
using System.Net;

namespace AutoFileBackup
{
    public class NetworkShare : IDisposable
    {
        private string? _remoteUncName;
        private bool _connected;

        public string? LastError { get; private set; }

        public bool Connect(string remoteUnc, string? username, string? password)
        {
            _remoteUncName = remoteUnc;
            _connected = false;
            LastError = null;

            if (string.IsNullOrEmpty(remoteUnc)) return false;

            if (string.IsNullOrEmpty(username)) return true;

            var shareRoot = ExtractShareRoot(remoteUnc);

            var netResource = new NetResource
            {
                Scope = ResourceScope.GlobalNetwork,
                ResourceType = ResourceType.Disk,
                DisplayType = ResourceDisplaytype.Share,
                RemoteName = shareRoot
            };

            int result = WNetAddConnection2(netResource, password, username, 0);

            if (result == 0)
            {
                _connected = true;
                return true;
            }
            else if (result == 1219) // ERROR_SESSION_CREDENTIAL_CONFLICT
            {
                // Already connected with different credentials or same. 
                // We assume it's fine or we can't fix it easily without disconnecting everything.
                LastError = "Session credential conflict (Error 1219). You might already be connected.";
                return true;
            }
            else if (result == 85) // ERROR_ALREADY_ASSIGNED
            {
                _connected = true;
                return true;
            }
            else
            {
                LastError = new Win32Exception(result).Message;
                return false;
            }
        }

        public void Disconnect()
        {
            if (_connected && !string.IsNullOrEmpty(_remoteUncName))
            {
                var shareRoot = ExtractShareRoot(_remoteUncName);
                WNetCancelConnection2(shareRoot, 0, true);
                _connected = false;
            }
        }

        public void Dispose()
        {
            Disconnect();
        }

        [DllImport("mpr.dll")]
        private static extern int WNetAddConnection2(NetResource netResource, string? password, string? username, int flags);

        [DllImport("mpr.dll")]
        private static extern int WNetCancelConnection2(string name, int flags, bool force);

        [StructLayout(LayoutKind.Sequential)]
        private class NetResource
        {
            public ResourceScope Scope;
            public ResourceType ResourceType;
            public ResourceDisplaytype DisplayType;
            public int Usage;
            public string? LocalName;
            public string? RemoteName;
            public string? Comment;
            public string? Provider;
        }

        private enum ResourceScope : int
        {
            Connected = 1,
            GlobalNetwork,
            Remembered,
            Recent,
            Context
        }

        private enum ResourceType : int
        {
            Any = 0,
            Disk = 1,
            Print = 2,
            Reserved = 8,
        }

        private enum ResourceDisplaytype : int
        {
            Generic = 0x0,
            Domain = 0x01,
            Server = 0x02,
            Share = 0x03,
            File = 0x04,
            Group = 0x05,
            Network = 0x06,
            Root = 0x07,
            Shareadmin = 0x08,
            Directory = 0x09,
            Tree = 0x0a,
            Ndscontainer = 0x0b
        }

        /// <summary>
        /// Extracts the share root from a UNC path: \\server\share\sub\dir → \\server\share
        /// </summary>
        private static string ExtractShareRoot(string uncPath)
        {
            if (string.IsNullOrEmpty(uncPath) || !uncPath.StartsWith(@"\\")) 
                return uncPath;

            var parts = uncPath.Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                return $@"\\{parts[0]}\{parts[1]}";
            }
            return uncPath;
        }
    }
}
