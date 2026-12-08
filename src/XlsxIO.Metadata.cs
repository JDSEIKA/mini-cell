using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml.Linq;

namespace MiniCell
{
    public static partial class XlsxIO
    {
        private static void AddMetadataRelationship(XDocument wbRelDoc, XDocument ctDoc, string metadataPart)
        {
            if (wbRelDoc == null || wbRelDoc.Root == null) return;
            XNamespace rns = wbRelDoc.Root.Name.Namespace;
            bool exists = false;
            foreach (XElement rel in wbRelDoc.Root.Elements(rns + "Relationship"))
                if (string.Equals(Attr(rel, "Type"), "http://schemas.openxmlformats.org/officeDocument/2006/relationships/sheetMetadata", StringComparison.OrdinalIgnoreCase)) exists = true;
            if (!exists)
            {
                int id = 1;
                HashSet<string> used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (XElement rel in wbRelDoc.Root.Elements(rns + "Relationship")) used.Add(Attr(rel, "Id") ?? "");
                while (used.Contains("rId" + id)) id++;
                wbRelDoc.Root.Add(new XElement(rns + "Relationship",
                    new XAttribute("Id", "rId" + id),
                    new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/sheetMetadata"),
                    new XAttribute("Target", "metadata.xml")));
            }
            if (ctDoc != null && ctDoc.Root != null)
            {
                XNamespace ct = ctDoc.Root.Name.Namespace;
                string partName = "/" + metadataPart;
                bool found = false;
                foreach (XElement ov in ctDoc.Root.Elements(ct + "Override"))
                    if (string.Equals(Attr(ov, "PartName"), partName, StringComparison.OrdinalIgnoreCase)) found = true;
                if (!found)
                    ctDoc.Root.Add(new XElement(ct + "Override", new XAttribute("PartName", partName),
                        new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheetMetadata+xml")));
            }
        }

        private static XDocument BuildMetadataDocument()
        {
            string xml = @"<metadata xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"" xmlns:xda=""http://schemas.microsoft.com/office/spreadsheetml/2017/dynamicarray""><metadataTypes count=""1""><metadataType name=""XLDAPR"" minSupportedVersion=""120000"" copy=""1"" pasteAll=""1"" pasteValues=""1"" merge=""1"" splitFirst=""1"" rowColShift=""1"" clearFormats=""1"" clearComments=""1"" assign=""1"" coerce=""1"" cellMeta=""1""/></metadataTypes><futureMetadata name=""XLDAPR"" count=""1""><bk><extLst><ext uri=""{bdbb8cdc-fa1e-496e-a857-3c3f30c029c3}""><xda:dynamicArrayProperties fDynamic=""1"" fCollapsed=""0""/></ext></extLst></bk></futureMetadata><cellMetadata count=""1""><bk><rc t=""1"" v=""0""/></bk></cellMetadata></metadata>";
            return XDocument.Parse(xml);
        }

        /// <summary>
        /// Excel guarda las matrices dinámicas con t="array" y ref, pero puede
        /// dejar los valores hijos como celdas normales. Al abrir hay que
        /// vaciarlos para que el motor vuelva a derramar y no dé #SPILL.
        /// </summary>
        private static void NormalizeArrayFormulaRanges(Sheet sheet)
        {
            List<KeyValuePair<long, Cell>> entries = new List<KeyValuePair<long, Cell>>();
            foreach (KeyValuePair<long, Cell> entry in sheet.Cells) entries.Add(entry);
            foreach (KeyValuePair<long, Cell> entry in entries)
            {
                int ownerRow, ownerCol;
                CellStore.DecodeKey(entry.Key, out ownerRow, out ownerCol);
                Cell cell = entry.Value;
                if (cell == null || !cell.IsFormula) continue;
                if (!string.Equals(cell.SourceFormulaType, "array", StringComparison.OrdinalIgnoreCase)) continue;
                string range = cell.SourceFormulaRef;
                if (string.IsNullOrEmpty(range)) continue;
                string[] parts = range.Split(':');
                if (parts.Length > 2) continue;
                int r1, c1, r2, c2; bool ar, ac;
                if (!AddressUtil.TryParseCell(parts[0].Replace("$", ""), out r1, out c1, out ar, out ac)) continue;
                r2 = r1; c2 = c1;
                if (parts.Length == 2 && !AddressUtil.TryParseCell(parts[1].Replace("$", ""), out r2, out c2, out ar, out ac)) continue;
                if (r1 > r2) { int tr = r1; r1 = r2; r2 = tr; }
                if (c1 > c2) { int tc = c1; c1 = c2; c2 = tc; }
                if ((long)(r2 - r1 + 1) * (c2 - c1 + 1) > 100000) continue;
                for (int r = r1; r <= r2; r++)
                    for (int c = c1; c <= c2; c++)
                    {
                        if (r == ownerRow && c == ownerCol) continue;
                        Cell child = sheet.GetCell(r, c);
                        if (child == null || child.IsFormula) continue;
                        child.SetFormula(null);
                        child.SetRaw(null);
                        child.ResetAst();
                        child.SetValue(CellValue.Empty);
                        child.SetCachedValue(CellValue.Empty);
                        child.SetHasCachedValue(false);
                        child.SetSpillOwner(0);
                        child.SetDirty(false);
                    }
            }
        }

    }
}