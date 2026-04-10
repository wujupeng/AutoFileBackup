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

            // If no credentials, just try to access (or it's local)
            if (string.IsNullOrEmpty(username)) return true;

            var netResource = new NetResource
            {
                Scope = ResourceScope.GlobalNetwork,
                ResourceType = ResourceType.Disk,
                DisplayType = ResourceDisplaytype.Share,
                RemoteName = remoteUnc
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
                WNetCancelConnection2(_remoteUncName, 0, true);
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
    }
}
