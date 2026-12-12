using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace MiniCell
{
    /// <summary>Escribe tablas dinamicas nuevas como partes OOXML.</summary>
    internal static class PivotWriter
    {
        private static readonly XNamespace Ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private static readonly XNamespace Rns = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private static readonly XNamespace PkgRel = "http://schemas.openxmlformats.org/package/2006/relationships";

        public sealed class Job
        {
            public Sheet Sheet;
            public PivotRange Pivot;
            public int Number;
            public int CacheId;
        }

        public static List<Job> Collect(Workbook wb)
        {
            List<Job> jobs = new List<Job>();
            int n = 0;
            foreach (Sheet sheet in wb.Sheets)
                foreach (PivotRange pivot in sheet.PivotRanges)
                {
                    if (pivot == null || pivot.Cache == null || pivot.Cache.FieldNames.Count == 0) continue;
                    n++;
                    jobs.Add(new Job { Sheet = sheet, Pivot = pivot, Number = n, CacheId = n });
                }
            return jobs;
        }

        public static void AddContentTypes(XElement contentTypes, List<Job> jobs)
        {
            foreach (Job job in jobs)
            {
                contentTypes.Add(new XElement(contentTypes.Name.Namespace + "Override",
                    new XAttribute("PartName", "/xl/pivotCache/pivotCacheDefinition" + job.Number + ".xml"),
                    new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.pivotCacheDefinition+xml")));
                contentTypes.Add(new XElement(contentTypes.Name.Namespace + "Override",
                    new XAttribute("PartName", "/xl/pivotCache/pivotCacheRecords" + job.Number + ".xml"),
                    new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.pivotCacheRecords+xml")));
                contentTypes.Add(new XElement(contentTypes.Name.Namespace + "Override",
                    new XAttribute("PartName", "/xl/pivotTables/pivotTable" + job.Number + ".xml"),
                    new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.pivotTable+xml")));
            }
        }

        public static void AddWorkbookRels(XElement wbRels, List<Job> jobs)
        {
            foreach (Job job in jobs)
                wbRels.Add(new XElement(PkgRel + "Relationship",
                    new XAttribute("Id", "rIdPivotCache" + job.Number),
                    new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/pivotCacheDefinition"),
                    new XAttribute("Target", "pivotCache/pivotCacheDefinition" + job.Number + ".xml")));
        }

        public static XElement BuildPivotCaches(List<Job> jobs)
        {
            if (jobs.Count == 0) return null;
            XElement caches = new XElement(Ns + "pivotCaches");
            foreach (Job job in jobs)
                caches.Add(new XElement(Ns + "pivotCache",
                    new XAttribute("cacheId", job.CacheId.ToString(CultureInfo.InvariantCulture)),
                    new XAttribute(Rns + "id", "rIdPivotCache" + job.Number)));
            return caches;
        }

        public static void WriteParts(ZipArchive zip, List<Job> jobs)
        {
            foreach (Job job in jobs)
            {
                WriteXml(zip, "xl/pivotCache/pivotCacheDefinition" + job.Number + ".xml", BuildCacheDefinition(job));
                WriteXml(zip, "xl/pivotCache/pivotCacheRecords" + job.Number + ".xml", BuildCacheRecords(job));
                WriteXml(zip, "xl/pivotCache/_rels/pivotCacheDefinition" + job.Number + ".xml.rels", BuildCacheRels(job));
                WriteXml(zip, "xl/pivotTables/pivotTable" + job.Number + ".xml", BuildPivotTable(job));
            }
        }

        public static void AddSheetPart(XDocument sheetDoc, XDocument srels, Job job)
        {
            if (srels == null || srels.Root == null) return;
            srels.Root.Add(new XElement(PkgRel + "Relationship",
                new XAttribute("Id", "rIdPivot" + job.Number),
                new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/pivotTable"),
                new XAttribute("Target", "../pivotTables/pivotTable" + job.Number + ".xml")));

        }

        private static XDocument BuildCacheDefinition(Job job)
        {
            PivotRange p = job.Pivot;
            PivotCache cache = p.Cache;
            XElement fields = new XElement(Ns + "cacheFields",
                new XAttribute("count", cache.FieldNames.Count.ToString(CultureInfo.InvariantCulture)));
            for (int i = 0; i < cache.FieldNames.Count; i++)
            {
                List<string> texts = new List<string>();
                double min = double.MaxValue, max = double.MinValue;
                bool numeric = false;
                foreach (List<CellValue> row in cache.Rows)
                {
                    if (i >= row.Count) continue;
                    CellValue v = row[i];
                    if (v.Kind == ValueKind.Number) { numeric = true; if (v.Number < min) min = v.Number; if (v.Number > max) max = v.Number; }
                    else if (v.Kind == ValueKind.Text && !texts.Contains(v.Text ?? "")) texts.Add(v.Text ?? "");
                }
                XElement shared;
                if (texts.Count > 0)
                {
                    shared = new XElement(Ns + "sharedItems", new XAttribute("count", texts.Count.ToString(CultureInfo.InvariantCulture)));
                    foreach (string text in texts) shared.Add(new XElement(Ns + "s", new XAttribute("v", text)));
                }
                else if (numeric)
                {
                    List<double> numbers = new List<double>();
                    foreach (List<CellValue> row in cache.Rows)
                    {
                        if (i >= row.Count || row[i].Kind != ValueKind.Number) continue;
                        if (!numbers.Contains(row[i].Number)) numbers.Add(row[i].Number);
                    }
                    shared = new XElement(Ns + "sharedItems",
                        new XAttribute("count", numbers.Count.ToString(CultureInfo.InvariantCulture)),
                        new XAttribute("containsSemiMixedTypes", "0"), new XAttribute("containsString", "0"),
                        new XAttribute("containsNumber", "1"),
                        new XAttribute("minValue", min.ToString("R", CultureInfo.InvariantCulture)),
                        new XAttribute("maxValue", max.ToString("R", CultureInfo.InvariantCulture)));
                    foreach (double nv in numbers)
                        shared.Add(new XElement(Ns + "n", new XAttribute("v", nv.ToString("R", CultureInfo.InvariantCulture))));
                }
                else shared = new XElement(Ns + "sharedItems");
                fields.Add(new XElement(Ns + "cacheField", new XAttribute("name", cache.FieldNames[i]),
                    new XAttribute("numFmtId", "0"), shared));
            }
            string sourceRef = string.IsNullOrEmpty(cache.SourceRef) ? "A1" : cache.SourceRef;
            string sourceSheet = string.IsNullOrEmpty(cache.SourceSheet) ? job.Sheet.Name : cache.SourceSheet;
            XElement root = new XElement(Ns + "pivotCacheDefinition",
                new XAttribute(XNamespace.Xmlns + "r", Rns.NamespaceName),
                new XAttribute(Rns + "id", "rId1"),
                new XAttribute("refreshOnLoad", "1"),
                new XAttribute("createdVersion", "3"), new XAttribute("refreshedVersion", "3"),
                new XAttribute("recordCount", cache.Rows.Count.ToString(CultureInfo.InvariantCulture)),
                new XElement(Ns + "cacheSource", new XAttribute("type", "worksheet"),
                    new XElement(Ns + "worksheetSource", new XAttribute("ref", sourceRef), new XAttribute("sheet", sourceSheet))),
                fields);
            return new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), root);
        }

        private static XDocument BuildCacheRecords(Job job)
        {
            PivotCache cache = job.Pivot.Cache;
            XElement records = new XElement(Ns + "pivotCacheRecords",
                new XAttribute("count", cache.Rows.Count.ToString(CultureInfo.InvariantCulture)));
            Dictionary<int, List<string>> shared = new Dictionary<int, List<string>>();
            foreach (List<CellValue> row in cache.Rows)
            {
                XElement r = new XElement(Ns + "r");
                for (int i = 0; i < cache.FieldNames.Count; i++)
                {
                    CellValue v = i < row.Count ? row[i] : CellValue.Empty;
                    if (v.Kind == ValueKind.Number) r.Add(new XElement(Ns + "n", new XAttribute("v", v.Number.ToString("R", CultureInfo.InvariantCulture))));
                    else if (v.Kind == ValueKind.Text)
                    {
                        List<string> values;
                        if (!shared.TryGetValue(i, out values)) { values = new List<string>(); shared[i] = values; }
                        string text = v.Text ?? "";
                        int index = values.IndexOf(text);
                        if (index < 0) { values.Add(text); index = values.Count - 1; }
                        r.Add(new XElement(Ns + "x", new XAttribute("v", index.ToString(CultureInfo.InvariantCulture))));
                    }
                    else if (v.Kind == ValueKind.Bool) r.Add(new XElement(Ns + "b", new XAttribute("v", v.Bool ? "1" : "0")));
                    else r.Add(new XElement(Ns + "m"));
                }
                records.Add(r);
            }
            return new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), records);
        }

        private static XDocument BuildCacheRels(Job job)
        {
            XElement rels = new XElement(PkgRel + "Relationships",
                new XElement(PkgRel + "Relationship", new XAttribute("Id", "rId1"),
                    new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/pivotCacheRecords"),
                    new XAttribute("Target", "pivotCacheRecords" + job.Number + ".xml")));
            return new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), rels);
        }

        private static XDocument BuildPivotTable(Job job)
        {
            PivotRange p = job.Pivot; PivotCache cache = p.Cache;
            int rowField = p.RowFields.Count > 0 ? p.RowFields[0] : p.RowField;
            int colField = p.ColField;
            int dataField = p.DataFields.Count > 0 ? p.DataFields[0] : -1;
            List<int> rowItems = Distinct(cache, rowField);
            List<int> colItems = colField >= 0 ? Distinct(cache, colField) : new List<int>();
            XElement pivotFields = new XElement(Ns + "pivotFields", new XAttribute("count", cache.FieldNames.Count));
            for (int i = 0; i < cache.FieldNames.Count; i++)
            {
                XElement f = new XElement(Ns + "pivotField", new XAttribute("showAll", "0"));
                if (i == rowField)
                {
                    f.SetAttributeValue("axis", "axisRow");
                    XElement items = new XElement(Ns + "items", new XAttribute("count", rowItems.Count + 1));
                    foreach (int x in rowItems) items.Add(new XElement(Ns + "item", new XAttribute("x", x)));
                    items.Add(new XElement(Ns + "item", new XAttribute("t", "default")));
                    f.Add(items);
                }
                else if (i == colField)
                {
                    f.SetAttributeValue("axis", "axisCol");
                    XElement items = new XElement(Ns + "items", new XAttribute("count", colItems.Count + 1));
                    foreach (int x in colItems) items.Add(new XElement(Ns + "item", new XAttribute("x", x)));
                    items.Add(new XElement(Ns + "item", new XAttribute("t", "default")));
                    f.Add(items);
                }
                else
                {
                    if (p.DataFields.IndexOf(i) >= 0) f.SetAttributeValue("dataField", "1");
                }
                pivotFields.Add(f);
            }
            XElement table = new XElement(Ns + "pivotTableDefinition",
                new XAttribute(XNamespace.Xmlns + "r", Rns.NamespaceName),
                new XAttribute("name", "Pivote" + job.Number),
                new XAttribute("cacheId", job.CacheId.ToString(CultureInfo.InvariantCulture)),
                new XAttribute("dataCaption", "Valores"),
                new XAttribute("updatedVersion", "6"), new XAttribute("minRefreshableVersion", "3"),
                new XAttribute("createdVersion", "6"), new XAttribute("indent", "0"),
                new XAttribute("outline", "1"), new XAttribute("outlineData", "1"),
                new XElement(Ns + "location",
                    new XAttribute("ref", AddressUtil.RangeName(p.Row1, p.Col1, p.Row2, p.Col2)),
                    new XAttribute("firstHeaderRow", "1"), new XAttribute("firstDataRow", "1"),
                    new XAttribute("firstDataCol", "1")),
                pivotFields);
            if (rowField >= 0) table.Add(new XElement(Ns + "rowFields", new XAttribute("count", "1"), new XElement(Ns + "field", new XAttribute("x", rowField))));
            if (rowField >= 0)
            {
                XElement rows = new XElement(Ns + "rowItems", new XAttribute("count", rowItems.Count + 1));
                foreach (int x in rowItems) rows.Add(new XElement(Ns + "i", new XElement(Ns + "x", new XAttribute("v", x))));
                rows.Add(new XElement(Ns + "i", new XAttribute("t", "grand"), new XElement(Ns + "x")));
                table.Add(rows);
            }
            if (colField >= 0)
            {
                table.Add(new XElement(Ns + "colFields", new XAttribute("count", "1"), new XElement(Ns + "field", new XAttribute("x", colField))));
                XElement cols = new XElement(Ns + "colItems", new XAttribute("count", colItems.Count + 1));
                foreach (int x in colItems) cols.Add(new XElement(Ns + "i", new XElement(Ns + "x", new XAttribute("v", x))));
                cols.Add(new XElement(Ns + "i", new XAttribute("t", "grand"), new XElement(Ns + "x")));
                table.Add(cols);
            }
            else if (p.DataFields.Count > 1)
            {
                table.Add(new XElement(Ns + "colFields", new XAttribute("count", "1"), new XElement(Ns + "field", new XAttribute("x", "-2"))));
                XElement cols = new XElement(Ns + "colItems", new XAttribute("count", p.DataFields.Count));
                cols.Add(new XElement(Ns + "i", new XElement(Ns + "x")));
                for (int di = 1; di < p.DataFields.Count; di++)
                    cols.Add(new XElement(Ns + "i", new XAttribute("i", di),
                        new XElement(Ns + "x", new XAttribute("v", di))));
                table.Add(cols);
            }
            if (p.DataFields.Count > 0)
            {
                XElement dataFields = new XElement(Ns + "dataFields",
                    new XAttribute("count", p.DataFields.Count.ToString(CultureInfo.InvariantCulture)));
                for (int di = 0; di < p.DataFields.Count; di++)
                {
                    int fld = p.DataFields[di];
                    string name = di < p.DataNames.Count ? p.DataNames[di] : cache.FieldNames[fld];
                    string subtotal = Subtotal(PivotCalc.AggregateAt(p, di));
                    dataFields.Add(new XElement(Ns + "dataField",
                        new XAttribute("name", AggregateName(PivotCalc.AggregateAt(p, di)) + " de " + name + (p.DataFields.Count > 1 ? " " + (di + 1).ToString(CultureInfo.InvariantCulture) : "")),
                        new XAttribute("fld", fld), new XAttribute("baseField", "0"),
                        new XAttribute("baseItem", "0"), new XAttribute("subtotal", subtotal)));
                }
                table.Add(dataFields);
            }
            table.Add(new XElement(Ns + "pivotTableStyleInfo",
                new XAttribute("name", string.IsNullOrEmpty(p.StyleName) ? "PivotStyleLight16" : p.StyleName),
                new XAttribute("showRowHeaders", p.ShowRowHeaders ? "1" : "0"),
                new XAttribute("showColHeaders", p.ShowColHeaders ? "1" : "0"),
                new XAttribute("showRowStripes", p.ShowRowStripes ? "1" : "0"),
                new XAttribute("showColStripes", "0"), new XAttribute("showLastColumn", "1")));
            return new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), table);
        }

        private static string AggregateName(int aggregate)
        {
            switch (aggregate)
            {
                case 1: return "Cuenta";
                case 2: return "Promedio";
                case 3: return "Mín";
                case 4: return "Máx";
                default: return "Suma";
            }
        }

        private static string Subtotal(int aggregate)
        {
            switch (aggregate) { case 1: return "count"; case 2: return "average"; case 3: return "min"; case 4: return "max"; default: return "sum"; }
        }

        private static List<int> Distinct(PivotCache cache, int field)
        {
            List<string> seen = new List<string>(); List<int> result = new List<int>();
            if (field < 0) return result;
            foreach (List<CellValue> row in cache.Rows)
            {
                string v = field < row.Count ? row[field].ToDisplayString() : "";
                if (seen.Contains(v)) continue;
                seen.Add(v); result.Add(result.Count);
            }
            return result;
        }

        private static void WriteXml(ZipArchive zip, string path, XDocument doc)
        {
            ZipArchiveEntry entry = zip.CreateEntry(path, CompressionLevel.Optimal);
            using (Stream stream = entry.Open())
            using (XmlWriter writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new System.Text.UTF8Encoding(false) }))
                doc.Save(writer);
        }
    }
}
