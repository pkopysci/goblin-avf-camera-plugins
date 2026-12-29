using System.Collections.ObjectModel;
using Crestron.SimplSharp;
using goblin_tools.DataObjects;
using goblin_tools.GenericEventArgs;
using goblin_tools.Logging;
using goblin_tools.Logging.LoggingTypes;
using goblin_tools.NetComs;
using GoblinHardware.BaseDevice;
using GoblinHardware.CameraDevices;

namespace PtzOpticsCameras;

public class PtzOpticsG2Visca : BaseDevice, ICameraDevice, IPanTiltDevice, IZoomDevice, IPresetDevice, IDisposable
{
    private const int PollTime = 60000;
    private readonly List<CameraPreset> _presets = [];

    private Net8TcpClient? _client;
    private CTimer? _pollTimer;
    private string _hostname = string.Empty;
    private int _port;
    private bool _disposed;

    ~PtzOpticsG2Visca()
    {
        Dispose(false);
    }

    public bool SupportsSavingPresets => true;
    public override bool IsOnline => _client?.Connected ?? false;

    public void Initialize(string hostname, int port, string id, string label, string username, string password)
    {
        Logger.Debug(
            LogServiceTypes.Hardware,
            LogDeviceTypes.Camera,
            Id,
            $"Initialize()");

        IsInitialized = false;
        Id = id;
        Label = label;
        Manufacturer = "Ptz Optics";
        Model = "G2 Visca Camera";
        _hostname = hostname;
        _port = port;

        IsInitialized = true;
        DestroyClient();
        CreateClient();
    }

    public override void Connect()
    {
        if (_client is { Connected: true }) return;
        _client?.Connect();
    }

    public override void Disconnect()
    {
        if (_client is not { Connected: true }) return;
        _client?.Disconnect();
    }

    public void SetPanTilt(Vector2D direction)
    {
        if (!IsInitialized || !IsOnline) return;
        var command = ViscaCommandFactory.CreatePanTiltCommand((int)direction.X, (int)direction.Y);
        _client?.Send(command);
    }

    public void SetZoom(int speed)
    {
        if (!IsInitialized || !IsOnline) return;
        switch (speed)
        {
            case < 0:
                _client?.Send(ViscaCommandFactory.ZoomWideCommand);
                break;
            case > 0 :
                _client?.Send(ViscaCommandFactory.ZoomTelephotoCommand);
                break;
            default:
                _client?.Send(ViscaCommandFactory.ZoomStopCommand);
                break;
        }
    }

    public ReadOnlyCollection<CameraPreset> QueryAllPresets()
    {
        return new  ReadOnlyCollection<CameraPreset>(_presets);
    }

    public void SetPresetData(List<CameraPreset> presets)
    {
        _presets.Clear();
        _presets.AddRange(presets);
    }

    public void RecallPreset(string id)
    {
        if (!IsInitialized || !IsOnline || _presets.Count == 0) return;
        var preset = _presets.First(x => x.Id == id);
        if (string.IsNullOrEmpty(preset.Id))
        {
            Logger.Error(
                LogServiceTypes.Hardware,
                LogDeviceTypes.Camera,
                Id,
                $"RecallPreset() - preset with id '{id}' does not exist");
            return;
        }

        var command = ViscaCommandFactory.CreatePresetRecallCommand(preset.Number);
        _client?.Send(command);
    }

    public void SavePreset(string id)
    {
        if (!IsInitialized || !IsOnline || _presets.Count == 0) return;
        var preset = _presets.First(x => x.Id == id);
        if (string.IsNullOrEmpty(preset.Id))
        {
            Logger.Debug(
                LogServiceTypes.Hardware,
                LogDeviceTypes.Camera,
                Id,
                $"SavePreset() - preset with id '{id}' does not exist");
            return;
        }

        var command = ViscaCommandFactory.CreatePresetSaveCommand(preset.Number);
        _client?.Send(command);
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private void DestroyClient()
    {
        if (_client == null) return;
        _client.Disconnect();
        _client.ConnectionFailed -= ConnectFailedHandler;
        _client.ClientConnected -= OnConnectCallback;
        _client.StatusChanged -= ClientOnStatusChanged;
        _client.RxBytesReceived -= DataReceiveHandler;
        _client.Dispose();
        _client = null;
    }

    private void CreateClient()
    {
        if (_client != null || string.IsNullOrEmpty(_hostname)) return;
        _client = new Net8TcpClient(_hostname, _port) { EnableReconnect = true };
        _client.ConnectionFailed += ConnectFailedHandler;
        _client.ClientConnected += OnConnectCallback;
        _client.StatusChanged += ClientOnStatusChanged;
        _client.RxBytesReceived += DataReceiveHandler;
    }

    private void Dispose(bool disposing)
    {
        if (_disposed) return;
        if (disposing)
        {
            _pollTimer?.Dispose();
            _pollTimer = null;
            DestroyClient();
        }

        _disposed = true;
    }

    private void OnConnectCallback(object? sender, EventArgs eventArgs)
    {
        Logger.Debug(
            LogServiceTypes.Hardware,
            LogDeviceTypes.Camera,
            Id,
            $"OnConnectCallback() -  connected = {_client?.Connected}");

        NotifyOnlineStatus();

        if (_pollTimer == null)
        {
            _pollTimer = new CTimer(PollTimerHandler, PollTime);
        }
        else
        {
            _pollTimer.Reset(PollTime);
        }
    }

    private void ClientOnStatusChanged(object? sender, EventArgs e)
    {
        NotifyOnlineStatus();
    }

    private void ConnectFailedHandler(object? sender, GenericSingleEventArgs<Exception> singleEventArgs)
    {
        Logger.Error(
            LogServiceTypes.Hardware,
            LogDeviceTypes.Camera,
            Id,
            $"connect failed:  {singleEventArgs.Arg.Message}");

        NotifyOnlineStatus();
    }

    private void DataReceiveHandler(object? sender, GenericSingleEventArgs<byte[]> genericSingleEventArgs)
    {
        Logger.Debug(
            LogServiceTypes.Hardware,
            LogDeviceTypes.Camera,
            Id,
            $"DataReceiveHandler() - num bytes received: {genericSingleEventArgs.Arg.Length}");
    }

    private void PollTimerHandler(object? callbackObject)
    {
        if (_client is not { Connected: true }) return;
        _client.Send(ViscaCommandFactory.PollCommand);
        if (_pollTimer != null && !_disposed)
        {
            _pollTimer.Reset(PollTime);
        }
    }
}
