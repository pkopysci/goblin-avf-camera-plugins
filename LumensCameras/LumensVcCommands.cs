namespace LumensCameras;

internal static class LumensVcCommands
{
    private const byte PanLeftByte = 0x01;
    private const byte PanRightByte = 0x02;
    private const byte TiltUpByte = PanLeftByte;
    private const byte TiltDownByte = PanRightByte;
    private const byte PanTiltStopByte = 0x03;
    private const byte SaveByte = 0x01;
    private const byte RecallByte = 0x02;

    public static readonly byte[] ZoomIn = [0x01, 0x00, 0x00, 0x06, 0x00, 0x00, 0x00, 0x00, 0x81, 0x01, 0x04, 0x07, 0x23, 0xFF];
    public static readonly byte[] ZoomOut = [0x01, 0x00, 0x00, 0x06, 0x00, 0x00, 0x00, 0x00, 0x81, 0x01, 0x04, 0x07, 0x33, 0xFF];

    public static readonly byte[] ZoomStop =
        [0x01, 0x00, 0x00, 0x06, 0x00, 0x00, 0x00, 0x00, 0x81, 0x01, 0x04, 0x07, 0x00, 0xFF];
    
    public static byte[] CreatePanTiltCommand(int xSpeed, int ySpeed)
    {
        // 0x01, 0x00, 0x00, 0x09, 0x00, 0x00, 0x00, 0x03, 0x81, 0x01, 0x06, 0x01, [panSpeed], [tiltSpeed], [pan], [tilt], 0xFF
        byte[] command =
            [0x01, 0x00, 0x00, 0x09, 0x00, 0x00, 0x00, 0x03, 0x81, 0x01, 0x06, 0x01, 0x00, 0x00, 0x00, 0x00, 0xFF];
        
        switch (xSpeed)
        {
            case > 0:
                command[12] = 0x10;
                command[14] = PanRightByte;
                break;
            case < 0:
                command[12] = 0x10;
                command[14] = PanLeftByte;
                break;
            default:
                command[12] = 0x00;
                command[14] = PanTiltStopByte;
                break;
        }
        
        switch (ySpeed)
        {
            case > 0:
                command[13] = 0x10;
                command[15] = TiltUpByte;
                break;
            case < 0:
                command[13] = 0x10;
                command[15] = TiltDownByte;
                break;
            default:
                command[13] = 0x00;
                command[15] = PanTiltStopByte;
                break;
        }
        
        return command;
    }

    public static byte[] CreatePresetSaveCommand(int preset) => CreatePresetCommand(SaveByte, (byte)preset);
    public static byte[] CreatePresetRecallCommand(int preset) => CreatePresetCommand(RecallByte, (byte)preset);
    private static byte[] CreatePresetCommand(byte saveOrRecall, byte preset)
    {
        // [ 0x01, 0x00, 0x00, 0x07, 0x00, 0x00, 0x00, 0x03, 0x81, 0x01, 0x04, 0x3F, [save/recall], [preset], 0xFF ]
        byte[] command = [0x01, 0x00, 0x00, 0x07, 0x00, 0x00, 0x00, 0x03, 0x81, 0x01, 0x04, 0x3F, 0x00, 0x00, 0xFF];
        command[12] = saveOrRecall;
        command[13] = preset;
        return command;
    }
}