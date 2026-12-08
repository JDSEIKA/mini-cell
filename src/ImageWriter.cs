using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Xml.Linq;

namespace MiniCell
{
    /// <summary>Dibuja imágenes insertadas al crear un paquete .xlsx nuevo.</summary>
    internal static class ImageWriter
    {
        private static readonly XNamespace Xdr = "http://schemas.openxmlformats.org/drawingml/2006/spreadsheetDrawing";
        private static readonly XNamespace A = "http://schemas.openxmlformats.org/drawingml/2006/main";
        private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

        internal sealed class Part
        {
            public string PartName;
            public byte[] Data;
        }

        public static XDocument BuildDrawing(Sheet sheet, int drawingNumber, int firstMediaNumber,
            out List<Part> media, out List<string> relationshipIds)
        {
            media = new List<Part>();
            relationshipIds = new List<string>();
            XElement root = new XElement(Xdr + "wsDr",
                new XAttribute(XNamespace.Xmlns + "xdr", Xdr.NamespaceName),
                new XAttribute(XNamespace.Xmlns + "a", A.NamespaceName),
                new XAttribute(XNamespace.Xmlns + "r", R.NamespaceName));
            int id = 1;
            for (int i = 0; i < sheet.Images.Count; i++)
            {
                SheetImage image = sheet.Images[i];
                if (image.Image == null) continue;
                int width = image.WidthPx > 0 ? image.WidthPx : image.Image.Width;
                int height = image.HeightPx > 0 ? image.HeightPx : image.Image.Height;
                if (width <= 0 || height <= 0) continue;
                long cx = Math.Max(1, (long)width) * 9525L;
                long cy = Math.Max(1, (long)height) * 9525L;
                string mediaName = "xl/media/image" + (firstMediaNumber + media.Count) + ".png";
                using (MemoryStream png = new MemoryStream())
                {
                    image.Image.Save(png, ImageFormat.Png);
                    media.Add(new Part { PartName = mediaName, Data = png.ToArray() });
                }
                string rid = "rId" + id;
                relationshipIds.Add(rid);
                XElement from = new XElement(Xdr + "from",
                    new XElement(Xdr + "col", Math.Max(0, image.FromCol)),
                    new XElement(Xdr + "colOff", Math.Max(0, image.FromColOff)),
                    new XElement(Xdr + "row", Math.Max(0, image.FromRow)),
                    new XElement(Xdr + "rowOff", Math.Max(0, image.FromRowOff)));
                XElement ext = new XElement(Xdr + "ext", new XAttribute("cx", cx), new XAttribute("cy", cy));
                XElement pic = new XElement(Xdr + "pic",
                    new XElement(Xdr + "nvPicPr",
                        new XElement(Xdr + "cNvPr", new XAttribute("id", id), new XAttribute("name", "Imagen " + id)),
                        new XElement(Xdr + "cNvPicPr", new XElement(A + "picLocks"))),
                    new XElement(Xdr + "blipFill",
                        new XElement(A + "blip", new XAttribute(R + "embed", rid)),
                        new XElement(A + "stretch", new XElement(A + "fillRect"))),
                    new XElement(Xdr + "spPr",
                        new XElement(A + "xfrm",
                            new XElement(A + "off", new XAttribute("x", 0), new XAttribute("y", 0)),
                            new XElement(A + "ext", new XAttribute("cx", cx), new XAttribute("cy", cy))),
                        new XElement(A + "prstGeom", new XAttribute("prst", "rect"), new XElement(A + "avLst"))));
                XElement anchor = new XElement(Xdr + "oneCellAnchor", from, ext, pic,
                    new XElement(Xdr + "clientData"));
                root.Add(anchor);
                id++;
            }
            return new XDocument(root);
        }

        public static XDocument BuildDrawingRelationships(List<string> relationshipIds, int firstMediaNumber)
        {
            XElement root = new XElement(PkgRel + "Relationships");
            for (int i = 0; i < relationshipIds.Count; i++)
            {
                root.Add(new XElement(PkgRel + "Relationship",
                    new XAttribute("Id", relationshipIds[i]),
                    new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/image"),
                    new XAttribute("Target", "../media/image" + (firstMediaNumber + i) + ".png")));
            }
            return new XDocument(root);
        }

        public static void AddDrawingToSheet(XDocument sheetDoc, List<XDocument> relationships, string rid, int drawingNumber)
        {
            if (sheetDoc == null || sheetDoc.Root == null) return;
            sheetDoc.Root.SetAttributeValue(XNamespace.Xmlns + "r", R.NamespaceName);
            sheetDoc.Root.Add(new XElement(Ns + "drawing", new XAttribute(R + "id", rid)));
        }

        public static void AddSheetDrawingRelationship(XDocument relationships, string rid, int drawingNumber)
        {
            if (relationships == null) return;
            relationships.Root.Add(new XElement(PkgRel + "Relationship",
                new XAttribute("Id", rid),
                new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/drawing"),
                new XAttribute("Target", "../drawings/drawing" + drawingNumber + ".xml")));
        }

        private static XNamespace Ns { get { return "http://schemas.openxmlformats.org/spreadsheetml/2006/main"; } }
        private static XNamespace PkgRel { get { return "http://schemas.openxmlformats.org/package/2006/relationships"; } }
    }
}
