using ChihiroImage.Core.Interfaces;
using ChihiroImage.Swizzling;

namespace ChihiroImage.Core.Factories;

public static class SwizzleFactory
{
    public static ISwizzle Create(ConsoleType console, SwizzleType type)
    {
        if (type == SwizzleType.None) return new NoSwizzle();

        return (console, type) switch
        {
            (ConsoleType.PSVITA, SwizzleType.Swizzled) => new VitaSwizzle(),
            //(ConsoleType.PSP, SwizzleType.Swizzled) => new PspSwizzle(),
            //(ConsoleType.PS4, SwizzleType.Tiled) => new PS4TiledSwizzle(),
            _ => new NoSwizzle()
        };
    }
}