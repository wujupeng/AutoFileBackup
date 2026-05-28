using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Net;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using AutoFileSystem.Shared;

namespace AutoFileBackup
{
    /// <summary>
    /// Screen capture service using GDI for Windows 7/10/11.
    /// </summary>
    public sealed class ScreenCaptureService
    {
        /// <summary>
        /// Capture primary screen as JPEG with quality 1-100.
        /// </summary>
        public byte[] CapturePrimaryScreenJpeg(int quality)
        {
            var primary = Screen.PrimaryScreen;
            if (primary == null) return CreatePlaceholderJpeg("No primary screen", quality);
            var bounds = primary.Bounds;
            if (bounds.Width <= 0 || bounds.Height <= 0) return CreatePlaceholderJpeg("Invalid primary screen bounds", quality);
            return CaptureRegionJpeg(bounds, quality);
        }

        public byte[] CaptureScreenJpeg(int monitorIndex, int quality)
        {
            var screens = Screen.AllScreens;
            if (screens.Length == 0) return CreatePlaceholderJpeg("No active display detected", quality);
            if (monitorIndex < 0 || monitorIndex >= screens.Length)
            {
                monitorIndex = 0;
            }
            var bounds = screens[monitorIndex].Bounds;
            if (bounds.Width <= 0 || bounds.Height <= 0) return CreatePlaceholderJpeg("Invalid screen bounds", quality);
            return CaptureRegionJpeg(bounds, quality);
        }

        /// <summary>
        /// Capture a region as JPEG with quality 1-100.
        /// </summary>
        public byte[] CaptureRegionJpeg(Rectangle region, int quality)
        {
            if (region.Width <= 0 || region.Height <= 0) return CreatePlaceholderJpeg("Empty capture region", quality);
            try
            {
                using var bitmap = new Bitmap(region.Width, region.Height, PixelFormat.Format24bppRgb);
                using var graphics = Graphics.FromImage(bitmap);
                graphics.CopyFromScreen(region.Location, Point.Empty, region.Size);

                using var ms = new System.IO.MemoryStream();
                var encoder = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
                var parameters = new EncoderParameters(1);
                parameters.Param[0] = new EncoderParameter(Encoder.Quality, Math.Clamp(quality, 1, 100));
                bitmap.Save(ms, encoder, parameters);
                return ms.ToArray();
            }
            catch (Exception ex)
            {
                return CreatePlaceholderJpeg(ex.Message, quality);
            }
        }

        private byte[] CreatePlaceholderJpeg(string message, int quality)
        {
            using var bitmap = new Bitmap(1280, 720, PixelFormat.Format24bppRgb);
            using var graphics = Graphics.FromImage(bitmap);
            graphics.Clear(Color.FromArgb(30, 34, 40));
            using var titleBrush = new SolidBrush(Color.White);
            using var textBrush = new SolidBrush(Color.Gainsboro);
            using var titleFont = new Font("Segoe UI", 26, FontStyle.Bold);
            using var textFont = new Font("Segoe UI", 18, FontStyle.Regular);
            var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            graphics.DrawString("Remote stream unavailable", titleFont, titleBrush, 40, 40);
            graphics.DrawString(message, textFont, textBrush, 40, 100);
            graphics.DrawString(now, textFont, textBrush, 40, 140);

            using var ms = new System.IO.MemoryStream();
            var encoder = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
            var parameters = new EncoderParameters(1);
            parameters.Param[0] = new EncoderParameter(Encoder.Quality, Math.Clamp(quality, 1, 100));
            bitmap.Save(ms, encoder, parameters);
            return ms.ToArray();
        }
    }

    /// <summary>
    /// SendInput-based input controller.
    /// </summary>
    public sealed class InputControlService
    {
        public int TargetMonitorIndex { get; set; }

        /// <summary>
        /// Move mouse to absolute screen coordinates.
        /// </summary>
        public void MoveMouseTo(int x, int y)
        {
            var virtualX = GetSystemMetrics(76);
            var virtualY = GetSystemMetrics(77);
            var virtualWidth = GetSystemMetrics(78);
            var virtualHeight = GetSystemMetrics(79);
            if (virtualWidth <= 0 || virtualHeight <= 0) return;
            var safeX = Math.Clamp(x, virtualX, virtualX + Math.Max(0, virtualWidth - 1));
            var safeY = Math.Clamp(y, virtualY, virtualY + Math.Max(0, virtualHeight - 1));
            if (SetCursorPos(safeX, safeY)) return;
            var normalizedX = (int)Math.Round((safeX - virtualX) * 65535.0 / Math.Max(1, virtualWidth - 1));
            var normalizedY = (int)Math.Round((safeY - virtualY) * 65535.0 / Math.Max(1, virtualHeight - 1));
            var input = new INPUT
            {
                type = INPUT_MOUSE,
                U = new InputUnion
                {
                    mi = new MOUSEINPUT
                    {
                        dx = normalizedX,
                        dy = normalizedY,
                        dwFlags = MOUSEEVENTF_MOVE | MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_VIRTUALDESK
                    }
                }
            };
            SendInput(1, new[] { input }, Marshal.SizeOf<INPUT>());
        }

        public void MoveMouseToNormalized(int x, int y, int scale)
        {
            if (scale <= 0) return;
            var bounds = GetTargetMonitorBounds();
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            var ratioX = Math.Clamp(x / (double)scale, 0.0, 1.0);
            var ratioY = Math.Clamp(y / (double)scale, 0.0, 1.0);
            var targetX = bounds.Left + (int)Math.Round((bounds.Width - 1) * ratioX);
            var targetY = bounds.Top + (int)Math.Round((bounds.Height - 1) * ratioY);
            MoveMouseTo(targetX, targetY);
        }

        private Rectangle GetTargetMonitorBounds()
        {
            var screens = Screen.AllScreens;
            if (screens.Length == 0) return Screen.PrimaryScreen?.Bounds ?? Rectangle.Empty;
            var idx = TargetMonitorIndex;
            if (idx < 0 || idx >= screens.Length) idx = 0;
            return screens[idx].Bounds;
        }

        /// <summary>
        /// Perform a left mouse click.
        /// </summary>
        public void LeftClick()
        {
            var down = new INPUT
            {
                type = INPUT_MOUSE,
                U = new InputUnion { mi = new MOUSEINPUT { dwFlags = MOUSEEVENTF_LEFTDOWN } }
            };
            var up = new INPUT
            {
                type = INPUT_MOUSE,
                U = new InputUnion { mi = new MOUSEINPUT { dwFlags = MOUSEEVENTF_LEFTUP } }
            };
            SendInput(2, new[] { down, up }, Marshal.SizeOf<INPUT>());
        }

        public void LeftDown()
        {
            var down = new INPUT
            {
                type = INPUT_MOUSE,
                U = new InputUnion { mi = new MOUSEINPUT { dwFlags = MOUSEEVENTF_LEFTDOWN } }
            };
            SendInput(1, new[] { down }, Marshal.SizeOf<INPUT>());
        }

        public void LeftUp()
        {
            var up = new INPUT
            {
                type = INPUT_MOUSE,
                U = new InputUnion { mi = new MOUSEINPUT { dwFlags = MOUSEEVENTF_LEFTUP } }
            };
            SendInput(1, new[] { up }, Marshal.SizeOf<INPUT>());
        }

        public void LeftDoubleClick()
        {
            var down1 = new INPUT
            {
                type = INPUT_MOUSE,
                U = new InputUnion { mi = new MOUSEINPUT { dwFlags = MOUSEEVENTF_LEFTDOWN } }
            };
            var up1 = new INPUT
            {
                type = INPUT_MOUSE,
                U = new InputUnion { mi = new MOUSEINPUT { dwFlags = MOUSEEVENTF_LEFTUP } }
            };
            var down2 = new INPUT
            {
                type = INPUT_MOUSE,
                U = new InputUnion { mi = new MOUSEINPUT { dwFlags = MOUSEEVENTF_LEFTDOWN } }
            };
            var up2 = new INPUT
            {
                type = INPUT_MOUSE,
                U = new InputUnion { mi = new MOUSEINPUT { dwFlags = MOUSEEVENTF_LEFTUP } }
            };
            SendInput(4, new[] { down1, up1, down2, up2 }, Marshal.SizeOf<INPUT>());
        }

        /// <summary>
        /// Send Unicode text as keyboard input.
        /// </summary>
        public void SendText(string text)
        {
            foreach (var ch in text)
            {
                var down = new INPUT
                {
                    type = INPUT_KEYBOARD,
                    U = new InputUnion
                    {
                        ki = new KEYBDINPUT
                        {
                            wScan = ch,
                            dwFlags = KEYEVENTF_UNICODE
                        }
                    }
                };
                var up = new INPUT
                {
                    type = INPUT_KEYBOARD,
                    U = new InputUnion
                    {
                        ki = new KEYBDINPUT
                        {
                            wScan = ch,
                            dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP
                        }
                    }
                };
                SendInput(2, new[] { down, up }, Marshal.SizeOf<INPUT>());
            }
        }

        public void SendVirtualKey(ushort vk, bool ctrl, bool alt, bool shift, bool meta)
        {
            var inputs = new List<INPUT>();
            if (ctrl) inputs.Add(CreateKeyInput(VK_CONTROL, false));
            if (alt) inputs.Add(CreateKeyInput(VK_MENU, false));
            if (shift) inputs.Add(CreateKeyInput(VK_SHIFT, false));
            if (meta) inputs.Add(CreateKeyInput(VK_LWIN, false));
            inputs.Add(CreateKeyInput(vk, false));
            inputs.Add(CreateKeyInput(vk, true));
            if (meta) inputs.Add(CreateKeyInput(VK_LWIN, true));
            if (shift) inputs.Add(CreateKeyInput(VK_SHIFT, true));
            if (alt) inputs.Add(CreateKeyInput(VK_MENU, true));
            if (ctrl) inputs.Add(CreateKeyInput(VK_CONTROL, true));
            if (inputs.Count == 0) return;
            SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<INPUT>());
        }

        private static INPUT CreateKeyInput(ushort vk, bool keyUp)
        {
            return new INPUT
            {
                type = INPUT_KEYBOARD,
                U = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = vk,
                        dwFlags = keyUp ? KEYEVENTF_KEYUP : 0
                    }
                }
            };
        }

        private const uint INPUT_MOUSE = 0;
        private const uint INPUT_KEYBOARD = 1;
        private const uint MOUSEEVENTF_MOVE = 0x0001;
        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_ABSOLUTE = 0x8000;
        private const uint MOUSEEVENTF_VIRTUALDESK = 0x4000;
        private const uint KEYEVENTF_UNICODE = 0x0004;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const ushort VK_BACK = 0x08;
        private const ushort VK_TAB = 0x09;
        private const ushort VK_RETURN = 0x0D;
        private const ushort VK_SHIFT = 0x10;
        private const ushort VK_CONTROL = 0x11;
        private const ushort VK_MENU = 0x12;
        private const ushort VK_ESCAPE = 0x1B;
        private const ushort VK_SPACE = 0x20;
        private const ushort VK_PRIOR = 0x21;
        private const ushort VK_NEXT = 0x22;
        private const ushort VK_END = 0x23;
        private const ushort VK_HOME = 0x24;
        private const ushort VK_LEFT = 0x25;
        private const ushort VK_UP = 0x26;
        private const ushort VK_RIGHT = 0x27;
        private const ushort VK_DOWN = 0x28;
        private const ushort VK_INSERT = 0x2D;
        private const ushort VK_DELETE = 0x2E;
        private const ushort VK_LWIN = 0x5B;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetCursorPos(int X, int Y);

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public InputUnion U;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }
    }

    public sealed class RemoteControlCommandHandler
    {
        private readonly InputControlService _input;
        public int TargetMonitorIndex
        {
            get => _input.TargetMonitorIndex;
            set => _input.TargetMonitorIndex = value;
        }

        public RemoteControlCommandHandler(InputControlService input)
        {
            _input = input;
        }

        public void Handle(RemoteControlCommand command)
        {
            if (command == null) return;
            if (string.Equals(command.Type, "UI.Move", StringComparison.OrdinalIgnoreCase))
            {
                _input.MoveMouseTo(command.X, command.Y);
                return;
            }
            if (string.Equals(command.Type, "UI.MoveNormalized", StringComparison.OrdinalIgnoreCase))
            {
                _input.MoveMouseToNormalized(command.X, command.Y, 10000);
                return;
            }
            if (string.Equals(command.Type, "UI.Click", StringComparison.OrdinalIgnoreCase))
            {
                _input.MoveMouseTo(command.X, command.Y);
                _input.LeftClick();
                return;
            }
            if (string.Equals(command.Type, "UI.ClickNormalized", StringComparison.OrdinalIgnoreCase))
            {
                _input.MoveMouseToNormalized(command.X, command.Y, 10000);
                _input.LeftClick();
                return;
            }
            if (string.Equals(command.Type, "UI.DoubleClickNormalized", StringComparison.OrdinalIgnoreCase))
            {
                _input.MoveMouseToNormalized(command.X, command.Y, 10000);
                _input.LeftDoubleClick();
                return;
            }
            if (string.Equals(command.Type, "UI.MouseDown", StringComparison.OrdinalIgnoreCase))
            {
                _input.MoveMouseTo(command.X, command.Y);
                _input.LeftDown();
                return;
            }
            if (string.Equals(command.Type, "UI.MouseDownNormalized", StringComparison.OrdinalIgnoreCase))
            {
                _input.MoveMouseToNormalized(command.X, command.Y, 10000);
                _input.LeftDown();
                return;
            }
            if (string.Equals(command.Type, "UI.MouseUp", StringComparison.OrdinalIgnoreCase))
            {
                _input.MoveMouseTo(command.X, command.Y);
                _input.LeftUp();
                return;
            }
            if (string.Equals(command.Type, "UI.MouseUpNormalized", StringComparison.OrdinalIgnoreCase))
            {
                _input.MoveMouseToNormalized(command.X, command.Y, 10000);
                _input.LeftUp();
                return;
            }
            if (string.Equals(command.Type, "UI.Input", StringComparison.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrEmpty(command.Text))
                {
                    _input.SendText(command.Text);
                }
                return;
            }
            if (string.Equals(command.Type, "UI.Key", StringComparison.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrEmpty(command.Key))
                {
                    if (TryParseKeyToken(command.Key, out var vk, out var ctrl, out var alt, out var shift, out var meta))
                    {
                        _input.SendVirtualKey(vk, ctrl, alt, shift, meta);
                    }
                    else if (command.Key.Length == 1)
                    {
                        _input.SendText(command.Key);
                    }
                }
                return;
            }
            if (string.Equals(command.Type, "UI.RunWorkflow", StringComparison.OrdinalIgnoreCase))
            {
                if (command.Steps == null) return;
                foreach (var step in command.Steps)
                {
                    if (string.Equals(step.Action, "move", StringComparison.OrdinalIgnoreCase))
                    {
                        _input.MoveMouseTo(step.X, step.Y);
                    }
                    else if (string.Equals(step.Action, "click", StringComparison.OrdinalIgnoreCase))
                    {
                        _input.MoveMouseTo(step.X, step.Y);
                        _input.LeftClick();
                    }
                    else if (string.Equals(step.Action, "input", StringComparison.OrdinalIgnoreCase))
                    {
                        if (!string.IsNullOrEmpty(step.Text))
                        {
                            _input.SendText(step.Text);
                        }
                    }
                }
            }
        }

        private static bool TryParseKeyToken(string keyToken, out ushort vk, out bool ctrl, out bool alt, out bool shift, out bool meta)
        {
            vk = 0;
            ctrl = false;
            alt = false;
            shift = false;
            meta = false;
            if (string.IsNullOrWhiteSpace(keyToken)) return false;
            var parts = keyToken.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 0) return false;
            var keyPart = parts[^1];
            for (var i = 0; i < parts.Length - 1; i++)
            {
                var mod = parts[i];
                if (string.Equals(mod, "Ctrl", StringComparison.OrdinalIgnoreCase)) ctrl = true;
                else if (string.Equals(mod, "Alt", StringComparison.OrdinalIgnoreCase)) alt = true;
                else if (string.Equals(mod, "Shift", StringComparison.OrdinalIgnoreCase)) shift = true;
                else if (string.Equals(mod, "Meta", StringComparison.OrdinalIgnoreCase) || string.Equals(mod, "Win", StringComparison.OrdinalIgnoreCase)) meta = true;
            }
            return TryMapVirtualKey(keyPart, out vk);
        }

        private static bool TryMapVirtualKey(string key, out ushort vk)
        {
            vk = key switch
            {
                "Enter" => 0x0D,
                "Tab" => 0x09,
                "Backspace" => 0x08,
                "Escape" => 0x1B,
                "Delete" => 0x2E,
                "Insert" => 0x2D,
                "Home" => 0x24,
                "End" => 0x23,
                "PageUp" => 0x21,
                "PageDown" => 0x22,
                "ArrowUp" => 0x26,
                "ArrowDown" => 0x28,
                "ArrowLeft" => 0x25,
                "ArrowRight" => 0x27,
                "Space" => 0x20,
                "F1" => 0x70,
                "F2" => 0x71,
                "F3" => 0x72,
                "F4" => 0x73,
                "F5" => 0x74,
                "F6" => 0x75,
                "F7" => 0x76,
                "F8" => 0x77,
                "F9" => 0x78,
                "F10" => 0x79,
                "F11" => 0x7A,
                "F12" => 0x7B,
                _ => 0
            };
            if (vk != 0) return true;
            if (key.Length == 1)
            {
                var ch = char.ToUpperInvariant(key[0]);
                if (ch is >= 'A' and <= 'Z')
                {
                    vk = (ushort)ch;
                    return true;
                }
                if (ch is >= '0' and <= '9')
                {
                    vk = (ushort)ch;
                    return true;
                }
            }
            return false;
        }
    }

    public sealed class DirectWebSocketRelay : IDisposable
    {
        private readonly ConcurrentDictionary<string, WebSocket> _viewers = new();
        private HttpListener? _listener;
        private CancellationTokenSource? _cts;
        private Task? _acceptLoop;

        public int Port { get; }
        public string Path { get; }

        public DirectWebSocketRelay(int port, string path)
        {
            Port = port;
            Path = path.StartsWith("/") ? path : "/" + path;
        }

        public void Start()
        {
            if (_listener != null) return;
            _cts = new CancellationTokenSource();
            _listener = new HttpListener();
            _listener.Prefixes.Add($"http://+:{Port}/");
            _listener.Start();
            _acceptLoop = Task.Run(() => AcceptLoopAsync(_cts.Token));
        }

        public async Task BroadcastFrameAsync(byte[] payload, CancellationToken token)
        {
            foreach (var kv in _viewers)
            {
                var socket = kv.Value;
                if (socket.State != WebSocketState.Open)
                {
                    _viewers.TryRemove(kv.Key, out _);
                    continue;
                }
                try
                {
                    await socket.SendAsync(payload, WebSocketMessageType.Binary, true, token);
                }
                catch
                {
                    _viewers.TryRemove(kv.Key, out _);
                    try { socket.Abort(); } catch { }
                    try { socket.Dispose(); } catch { }
                }
            }
        }

        private async Task AcceptLoopAsync(CancellationToken token)
        {
            if (_listener == null) return;
            while (!token.IsCancellationRequested)
            {
                HttpListenerContext? context = null;
                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch
                {
                    if (token.IsCancellationRequested) break;
                    continue;
                }

                _ = Task.Run(() => HandleContextAsync(context, token), token);
            }
        }

        private async Task HandleContextAsync(HttpListenerContext context, CancellationToken token)
        {
            try
            {
                if (!context.Request.IsWebSocketRequest)
                {
                    context.Response.StatusCode = 400;
                    context.Response.Close();
                    return;
                }

                var reqPath = context.Request.Url?.AbsolutePath ?? "/";
                if (!string.Equals(reqPath, Path, StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.StatusCode = 404;
                    context.Response.Close();
                    return;
                }

                var wsContext = await context.AcceptWebSocketAsync(null);
                var id = Guid.NewGuid().ToString("N");
                var socket = wsContext.WebSocket;
                _viewers[id] = socket;
                await ReceiveLoopAsync(id, socket, token);
            }
            catch
            {
                try { context.Response.Close(); } catch { }
            }
        }

        private async Task ReceiveLoopAsync(string id, WebSocket socket, CancellationToken token)
        {
            var buffer = new byte[1024];
            try
            {
                while (socket.State == WebSocketState.Open && !token.IsCancellationRequested)
                {
                    var result = await socket.ReceiveAsync(buffer, token);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        try { await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "closed", CancellationToken.None); } catch { }
                        break;
                    }
                }
            }
            catch
            {
            }
            finally
            {
                _viewers.TryRemove(id, out _);
                try { socket.Dispose(); } catch { }
            }
        }

        public async Task StopAsync()
        {
            if (_cts == null) return;
            _cts.Cancel();
            if (_listener != null)
            {
                try { _listener.Stop(); } catch { }
                try { _listener.Close(); } catch { }
                _listener = null;
            }
            if (_acceptLoop != null)
            {
                try { await _acceptLoop; } catch { }
                _acceptLoop = null;
            }
            foreach (var kv in _viewers)
            {
                try { kv.Value.Abort(); } catch { }
                try { kv.Value.Dispose(); } catch { }
            }
            _viewers.Clear();
            _cts.Dispose();
            _cts = null;
        }

        public void Dispose()
        {
            _ = StopAsync();
        }
    }

    public sealed class RemoteStreamClient
    {
        private readonly ScreenCaptureService _capture = new ScreenCaptureService();
        private readonly DirectWebSocketRelay _directRelay = new DirectWebSocketRelay(19876, "/directstream");
        private ClientWebSocket? _socket;
        private CancellationTokenSource? _cts;
        private Task? _loop;
        private readonly SemaphoreSlim _startStopLock = new(1, 1);

        public bool IsRunning => _cts != null;

        public async Task StartAsync(string serverUrl, string agentId, RemoteStreamOptions options)
        {
            await _startStopLock.WaitAsync();
            try
            {
                if (_cts != null) return;

                var cts = new CancellationTokenSource();
                var socket = new ClientWebSocket();
                var relayStarted = false;
                try
                {
                    _directRelay.Start();
                    relayStarted = true;
                }
                catch
                {
                }

                try
                {
                    var baseUri = new Uri(serverUrl);
                    var scheme = baseUri.Scheme == "https" ? "wss" : "ws";
                    var builder = new UriBuilder(baseUri)
                    {
                        Scheme = scheme,
                        Path = "/remotestream",
                        Query = $"role=agent&agentId={Uri.EscapeDataString(agentId)}"
                    };

                    await socket.ConnectAsync(builder.Uri, cts.Token);
                    _cts = cts;
                    _socket = socket;
                    _loop = Task.Run(() => SendLoopAsync(options, cts.Token));
                }
                catch
                {
                    cts.Cancel();
                    cts.Dispose();
                    socket.Dispose();
                    if (relayStarted)
                    {
                        await _directRelay.StopAsync();
                    }
                    throw;
                }
            }
            finally
            {
                _startStopLock.Release();
            }
        }

        public async Task StopAsync()
        {
            await _startStopLock.WaitAsync();
            try
            {
                if (_cts == null)
                {
                    await _directRelay.StopAsync();
                    return;
                }

                _cts.Cancel();
                if (_socket != null)
                {
                    try
                    {
                        await _socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "stopped", CancellationToken.None);
                    }
                    catch
                    {
                    }
                    _socket.Dispose();
                    _socket = null;
                }

                _cts.Dispose();
                _cts = null;

                if (_loop != null)
                {
                    try
                    {
                        await _loop;
                    }
                    catch
                    {
                    }
                }
                _loop = null;
                await _directRelay.StopAsync();
            }
            finally
            {
                _startStopLock.Release();
            }
        }

        private async Task SendLoopAsync(RemoteStreamOptions options, CancellationToken token)
        {
            if (_socket == null) return;
            var fps = Math.Max(1, options.Fps);
            var delay = TimeSpan.FromMilliseconds(1000.0 / fps);

            while (!token.IsCancellationRequested)
            {
                byte[] frame;
                try
                {
                    frame = _capture.CaptureScreenJpeg(options.MonitorIndex, options.JpegQuality);
                }
                catch
                {
                    frame = Array.Empty<byte>();
                }
                if (frame.Length > 0)
                {
                    if (_socket.State == WebSocketState.Open)
                    {
                        try
                        {
                            await _socket.SendAsync(frame, WebSocketMessageType.Binary, true, token);
                        }
                        catch
                        {
                        }
                    }
                    await _directRelay.BroadcastFrameAsync(frame, token);
                }
                try
                {
                    await Task.Delay(delay, token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
