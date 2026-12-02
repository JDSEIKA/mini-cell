namespace CalcRapido
{
    /// <summary>
    /// Lectura de enteros little-endian compartida por los lectores binarios
    /// (.xls, contenedores OLE2 y fórmulas). Antes había tres copias.
    /// </summary>
    internal static class ByteReader
    {
        public static int U16(byte[] data, int offset)
        {
            if (data == null || offset < 0 || offset + 2 > data.Length) return 0;
            return data[offset] | (data[offset + 1] << 8);
        }

        public static uint U32(byte[] data, int offset)
        {
            if (data == null || offset < 0 || offset + 4 > data.Length) return 0;
            return (uint)(data[offset] | (data[offset + 1] << 8) |
                          (data[offset + 2] << 16) | (data[offset + 3] << 24));
        }
    }
}
