using System.Text;

namespace ChihiroImage.IO
{
    public static class BinaryWriterExtensions
    {
        public static void WriteInt16BE(this BinaryWriter writer, short value)
        {
            byte[] bytes = BitConverter.GetBytes(value);
            Array.Reverse(bytes);
            writer.Write(bytes);
        }

        public static void WriteInt32BE(this BinaryWriter writer, int value)
        {
            byte[] bytes = BitConverter.GetBytes(value);
            Array.Reverse(bytes);
            writer.Write(bytes);
        }

        public static void WriteNullTerminatedString(this BinaryWriter writer, string value, System.Text.Encoding encoding)
        {
            byte[] stringBytes = encoding.GetBytes(value);
            writer.Write(stringBytes);
            writer.Write((byte)0);
        }
        public static void WritePadding(this BinaryWriter writer, int align)
        {
            long pos = writer.BaseStream.Position;
            int padding = (int)(align - (pos % align)) % align;
            for (int i = 0; i < padding; i++)
                writer.Write((byte)0);
        }

    }
}
