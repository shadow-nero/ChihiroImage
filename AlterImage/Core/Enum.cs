namespace ChihiroImage;

public enum CompressionQuality
{
    Fast,
    Balanced,
    BestQuality
}
public enum PixelFormatType
{
    Indexed4,
    Indexed8,
    RGBA8888,
    ARGB8888,
    ABGR1555,
    RGBA5551,
    BGRA5551,
    ARGB1555,
    ABGR8888,
    RGB565,
    BGR565,
    BGRA8888,
    XRGB8888,
    XBGR8888,
    RGBX8888,
    BGRX8888,
    RABG8888,
    RAGB8888,
    BARG8888,
    BAGR8888,
    RGB888,
    BGR888,
    BGRA4444,
    ARGB4444,
    X8U24,
    U8,
    U16,
    F16,
    F32,
    F16x4,
    DXT1,
    DXT1Opaque,
    DXT2,
    DXT3,
    DXT4,
    DXT5,
    DXT7,
    ATI2,
    ABGR4444,
    RGBA4444,
    XRGB1555,
    XBGR1555,
    RGBX5551,
    BGRX5551,
    XRGB4444,
    XBGR4444,
    RGBX4444,
    BGRX4444,
}
public enum PixelChannel
{
    R,
    G,
    B,
    A,
    X 
}
public enum ConsoleType
{
    None,
    PSVITA,
    PS4,
    PSP,
    PC
}
public enum SwizzleType
{
    None,
    Swizzled,
    Tiled,
};

public enum EndianType
{
    LittleEndian,
    BigEndian
}