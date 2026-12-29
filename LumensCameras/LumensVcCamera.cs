using System.Collections.ObjectModel;
using Crestron.SimplSharp;
using Crestron.SimplSharp.CrestronSockets;
using goblin_tools.DataObjects;
using goblin_tools.Logging;
using goblin_tools.Logging.LoggingTypes;
using GoblinHardware.BaseDevice;
using GoblinHardware.CameraDevices;

namespace LumensCameras;

public class LumensVcCamera : BaseDevice,
    ICameraDevice,
    IPanTiltDevice,
    IZoomDevice,
    IPresetDevice,
    IDisposable
{
    private readonly UDPServer _udpServer = new();
    private List<CameraPreset> _presets = [];
    private bool _disposed;
    private string _hostname = string.Empty;
    private int  _port;

    public LumensVcCamera()
    {
        Manufacturer = "Lumens";
        Model = "VC PTZ Camera";
    }
    ~LumensVcCamera()
    {
        Dispose(false);
    }

    public bool SupportsSavingPresets => true;

    public override bool IsOnline => _udpServer.ServerStatus == SocketStatus.SOCKET_STATUS_CONNECTED;

    public void Initialize(string hostname, int port, string id, string label, string username, string password)
    {
        IsInitialized = false;
        _hostname = hostname;
        _port = port;
        Id = id;
        Label = label;
        IsInitialized = true;
    }

    public override void Connect()
    {
        if (!IsInitialized) return;
        _udpServer.EnableUDPServer(IPAddress.None, _port);
        NotifyOnlineStatus();
    }

    public override void Disconnect()
    {
        if (!IsInitialized) return;
        _udpServer.DisableUDPServer();
        NotifyOnlineStatus();
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
    
    public void SetZoom(int speed)
    {
        if (!IsInitialized || !IsOnline) return;
        var cmdBytes = speed switch
        {
            < 0 => LumensVcCommands.ZoomOut,
            > 0 => LumensVcCommands.ZoomIn,
            _ => LumensVcCommands.ZoomStop
        };
        
        _udpServer.SendDataAsync(cmdBytes, cmdBytes.Length, _hostname, _port, SendDataHandler);
    }

    public void SetPanTilt(Vector2D direction)
    {
        if (!IsInitialized || !IsOnline) return;
        var cmdBytes = LumensVcCommands.CreatePanTiltCommand((int)direction.X, (int)direction.Y);
        _udpServer.SendDataAsync(cmdBytes, cmdBytes.Length, _hostname, _port, SendDataHandler);
    }

    public ReadOnlyCollection<CameraPreset> QueryAllPresets()
    {
        return _presets.AsReadOnly();
    }

    public void SetPresetData(List<CameraPreset> presets)
    {
        _presets =  presets;
    }

    public void RecallPreset(string id)
    {
        if (!IsInitialized || !IsOnline) return;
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

        var command = LumensVcCommands.CreatePresetRecallCommand(preset.Number);
        _udpServer.SendDataAsync(command, command.Length, _hostname, _port, SendDataHandler);
    }

    public void SavePreset(string id)
    {
        if (!IsInitialized || !IsOnline) return;
        var preset = _presets.First(x => x.Id == id);
        if (string.IsNullOrEmpty(preset.Id))
        {
            Logger.Error(
                LogServiceTypes.Hardware,
                LogDeviceTypes.Camera,
                Id,
                $"SavePreset() - preset with id '{id}' does not exist");
            return;
        }

        var command = LumensVcCommands.CreatePresetSaveCommand(preset.Number);
        _udpServer.SendDataAsync(command, command.Length, _hostname, _port, SendDataHandler);
    }
    
    private void Dispose(bool disposing)
    {
        if (_disposed) return;
        if (disposing)
        {
            Disconnect();
            _udpServer.Dispose();
        }
        
        _disposed = true;
    }

    private void SendDataHandler(UDPServer sender, int bytesSent)
    {
        Logger.Debug(
            LogServiceTypes.Hardware,
            LogDeviceTypes.Camera,
            Id,
            $"SendDataHandler() bytesSent = {bytesSent}.");
    }
}