using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Threading;

namespace Dack;

public enum DackGlobalHotkeyCommand
{
    Boss,
    ToggleDesktopOverlay,
    ToggleOverlayInteraction,
    RefreshLiveSource
}

/// <summary>
/// Owns DACK's process-global safety shortcuts on a dedicated Windows message
/// thread. The Godot/main thread only consumes immutable commands.
/// </summary>
public sealed class WindowsGlobalHotkeyService : IDisposable
{
    private const uint WmHotkey = 0x0312;
    private const uint WmQuit = 0x0012;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModNoRepeat = 0x4000;
    private const uint VkB = 0x42;
    private const uint VkO = 0x4F;
    private const uint VkI = 0x49;
    private const uint VkR = 0x52;
    private const int BossHotkeyId = 0xDA01;
    private const int OverlayHotkeyId = 0xDA02;
    private const int InteractionHotkeyId = 0xDA03;
    private const int RefreshHotkeyId = 0xDA04;

    private readonly ConcurrentQueue<DackGlobalHotkeyCommand> _commands = new();
    private readonly ManualResetEventSlim _ready = new(false);
    private System.Threading.Thread? _thread;
    private uint _threadId;
    private volatile bool _active;
    private volatile bool _disposed;

    public bool IsActive => _active;
    public bool InteractionAvailable { get; private set; }
    public bool RefreshAvailable { get; private set; }
    public string StatusText { get; private set; } = "Global shortcuts not started.";

    public bool Start(TimeSpan timeout)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(WindowsGlobalHotkeyService));
        if (_thread is not null)
            return _active;
        if (!OperatingSystem.IsWindows())
        {
            StatusText = "Global shortcuts require Windows.";
            return false;
        }

        _thread = new System.Threading.Thread(MessageLoop)
        {
            IsBackground = true,
            Name = "DACK global safety hotkeys"
        };
        _thread.Start();
        if (!_ready.Wait(timeout))
        {
            StatusText = "Global shortcut registration timed out.";
            Stop();
            return false;
        }

        return _active;
    }

    public bool TryDequeue(out DackGlobalHotkeyCommand command)
        => _commands.TryDequeue(out command);

    private void MessageLoop()
    {
        bool bossRegistered = false;
        bool overlayRegistered = false;
        bool interactionRegistered = false;
        bool refreshRegistered = false;
        try
        {
            _threadId = GetCurrentThreadId();
            uint modifiers = ModControl | ModAlt | ModNoRepeat;
            bossRegistered = RegisterHotKey(IntPtr.Zero, BossHotkeyId, modifiers, VkB);
            overlayRegistered = RegisterHotKey(IntPtr.Zero, OverlayHotkeyId, modifiers, VkO);
            interactionRegistered = RegisterHotKey(IntPtr.Zero, InteractionHotkeyId, modifiers, VkI);
            refreshRegistered = RegisterHotKey(IntPtr.Zero, RefreshHotkeyId, modifiers, VkR);
            _active = bossRegistered && overlayRegistered;
            InteractionAvailable = interactionRegistered;
            RefreshAvailable = refreshRegistered;
            StatusText = _active
                ? $"Global Boss and Desktop Overlay shortcuts active; Interaction={(interactionRegistered ? "active" : "unavailable")}; Refresh={(refreshRegistered ? "active" : "unavailable")}."
                : $"Global shortcut registration failed (Boss={bossRegistered}, Overlay={overlayRegistered}, Interaction={interactionRegistered}, Refresh={refreshRegistered}).";
            _ready.Set();

            if (!_active)
                return;

            while (GetMessage(out NativeMessage message, IntPtr.Zero, 0, 0) > 0)
            {
                if (message.Message != WmHotkey)
                    continue;

                int id = unchecked((int)message.WParam.ToUInt64());
                if (id == BossHotkeyId)
                    _commands.Enqueue(DackGlobalHotkeyCommand.Boss);
                else if (id == OverlayHotkeyId)
                    _commands.Enqueue(DackGlobalHotkeyCommand.ToggleDesktopOverlay);
                else if (id == InteractionHotkeyId)
                    _commands.Enqueue(DackGlobalHotkeyCommand.ToggleOverlayInteraction);
                else if (id == RefreshHotkeyId)
                    _commands.Enqueue(DackGlobalHotkeyCommand.RefreshLiveSource);
            }
        }
        finally
        {
            if (bossRegistered)
                UnregisterHotKey(IntPtr.Zero, BossHotkeyId);
            if (overlayRegistered)
                UnregisterHotKey(IntPtr.Zero, OverlayHotkeyId);
            if (interactionRegistered)
                UnregisterHotKey(IntPtr.Zero, InteractionHotkeyId);
            if (refreshRegistered)
                UnregisterHotKey(IntPtr.Zero, RefreshHotkeyId);
            _active = false;
            InteractionAvailable = false;
            RefreshAvailable = false;
            _ready.Set();
        }
    }

    public void Stop()
    {
        if (_thread is null)
            return;

        uint threadId = _threadId;
        if (threadId != 0)
            PostThreadMessage(threadId, WmQuit, UIntPtr.Zero, IntPtr.Zero);
        if (_thread != System.Threading.Thread.CurrentThread)
            _thread.Join(TimeSpan.FromSeconds(1));
        _thread = null;
        _threadId = 0;
        _active = false;
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        Stop();
        _ready.Dispose();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeMessage
    {
        public IntPtr HWnd;
        public uint Message;
        public UIntPtr WParam;
        public IntPtr LParam;
        public uint Time;
        public NativePoint Point;
        public uint Private;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    private static extern int GetMessage(out NativeMessage message, IntPtr hWnd, uint messageFilterMin, uint messageFilterMax);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostThreadMessage(uint threadId, uint message, UIntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();
}
