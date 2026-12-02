namespace ChihiroImage.ChihiroImage.Encoding.Compression.CompressionHelpers
{
    public struct ColorRgba32
    {
        public byte r, g, b, a;
        public ColorRgba32(byte r, byte g, byte b, byte a)
        {
            this.r = r; this.g = g; this.b = b; this.a = a;
        }
        public ColorRgba32(byte r, byte g, byte b)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = 255;
        }
    }
}
