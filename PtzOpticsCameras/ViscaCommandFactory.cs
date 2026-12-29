namespace PtzOpticsCameras;

internal static class ViscaCommandFactory
{
    private const byte ResponseHeader = 0x90;
    private const byte Delimiter = 0xFF;
    private const byte Id = 0x81;
    private const byte SyntaxErrorRxByte = 0x02;
    private const byte BufferFullRxByte = 0x03;
    private const byte CommandCanceledRxByte = 0x04;
    private const byte NotExecutableRxByte = 0x41;

    private const byte PresetSaveByte = 0x01;
    private const byte PresetRecallByte = 0x02;

    private const byte PanLeftByte = 0x01;
    private const byte PanRightByte = 0x02;
    private const byte TiltUpByte = PanLeftByte;
    private const byte TiltDownByte = PanRightByte;
    private const byte PanTiltStopByte = 0x03;

    private static readonly byte[] PresetHeader = [Id, 0x01, 0x04, 0x3F];
    private static readonly byte[] PanTiltHeader = [Id, 0x01, 0x06, 0x01];
    private static readonly byte[] ZoomHeader = [Id, 0x01, 0x04, 0x07];

    public static readonly byte[] ZoomTelephotoCommand = [Id, 0x01, 0x04, 0x07, 0x02, Delimiter];
    public static readonly byte[] ZoomWideCommand = [Id, 0x01, 0x04, 0x07, 0x03, Delimiter];
    public static readonly byte[] ZoomStopCommand = [Id, 0x01, 0x04, 0x07, 0x00, Delimiter];

    public static readonly byte[] PollCommand = [Id, 0x09, 0x7E, 0x7E, 0x02, Delimiter];

    public static byte[] CreatePresetRecallCommand(int preset) => CreatePresetCommand(PresetRecallByte, (byte)preset);

    public static byte[] CreatePresetSaveCommand(int preset) => CreatePresetCommand(PresetSaveByte, (byte)preset);

    public static byte[] CreatePanTiltCommand(int xSpeed, int ySpeed)
    {
        var command = new byte[9];
        Array.Copy(PanTiltHeader, command, PanTiltHeader.Length);
        switch (xSpeed)
        {
            case > 0:
                command[4] = 0x10;
                command[6] = PanRightByte;
                break;
            case < 0:
                command[4] = 0x10;
                command[6] = PanLeftByte;
                break;
            default:
                command[4] = 0x00;
                command[6] = PanTiltStopByte;
                break;
        }
        
        switch (ySpeed)
        {
            case > 0:
                command[5] = 0x10;
                command[7] = TiltUpByte;
                break;
            case < 0:
                command[5] = 0x10;
                command[7] = TiltDownByte;
                break;
            default:
                command[5] = 0x00;
                command[7] = PanTiltStopByte;
                break;
        }

        command[8] = Delimiter;
        
        return command;
    }

    private static byte[] CreatePresetCommand(byte saveOrRecall, byte preset)
    {
        var command = new byte[7];
        var index = 0;
        foreach (var b in PresetHeader)
        {
            command[index] = b;
            index++;
        }

        command[index] = saveOrRecall;
        command[index + 1] = preset;
        command[index + 2] = Delimiter;
        ;
        return command;
    }
}