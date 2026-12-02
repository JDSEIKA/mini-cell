using System.IO;
using System.Xml;
using System.Xml.Linq;

namespace CalcRapido
{
    /// <summary>
    /// Lectura XML endurecida para los paquetes de Office: sin DTD, sin
    /// resolución de entidades externas y con tope de caracteres.
    /// </summary>
    internal static class SafeXml
    {
        public static XmlReader CreateReader(Stream stream, long maxCharacters)
        {
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.MaxCharactersInDocument = maxCharacters;
            settings.MaxCharactersFromEntities = 0;
            return XmlReader.Create(stream, settings);
        }

        public static XDocument Load(Stream stream, long maxCharacters)
        {
            using (XmlReader reader = CreateReader(stream, maxCharacters))
                return XDocument.Load(reader, LoadOptions.None);
        }
    }
}
