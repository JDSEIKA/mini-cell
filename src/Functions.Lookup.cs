using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MiniCell
{
    internal static partial class Builtins
    {
        private static CellValue FnVLookup(FunctionNode n, EvalContext ctx, bool vertical)
        {
            if (WrongArgs(n, 3, 4)) return CellValue.FromError(Errors.Value);
            CellValue lookup = Arg(n, 0, ctx);
            if (lookup.IsError) return lookup;
            CellValue tableValue = Arg(n, 1, ctx);
            if (tableValue.IsError) return tableValue;
            if (tableValue.Kind != ValueKind.Range) return CellValue.FromError(Errors.Value);
            double indexDouble; CellValue err = CellValue.Empty;
            if (!GetNumber(n, 2, ctx, out indexDouble, out err)) return err;
            int index = (int)Math.Truncate(indexDouble);
            if (index < 1) return CellValue.FromError(Errors.Value);
            bool approximate = true;
            if (n.Args.Count >= 4)
            {
                bool b;
                if (!GetBool(n, 3, ctx, out b, out err)) return err;
                approximate = b;
            }
            RangeRef r = ClampRange(tableValue.Range);
            int limit = vertical ? r.Rows : r.Cols;
            int indexLimit = vertical ? r.Cols : r.Rows;
            if (index > indexLimit) return CellValue.FromError(Errors.Ref);
            if (!approximate)
            {
                if (lookup.Kind == ValueKind.Empty)
                {
                    // Una referencia vacía casa con vacíos, 0, "" y FALSO: no se
                    // indexa para no multiplicar claves.
                    for (int k = 0; k < limit; k++)
                    {
                        CellValue key = vertical ? ctx.GetCell(r.Sheet, r.Row1 + k, r.Col1)
                                                 : ctx.GetCell(r.Sheet, r.Row1, r.Col1 + k);
                        if (key.IsError) continue;
                        if (!ValuesEqual(key, lookup)) continue;
                        if (vertical) return ctx.GetCell(r.Sheet, r.Row1 + k, r.Col1 + index - 1);
                        return ctx.GetCell(r.Sheet, r.Row1 + index - 1, r.Col1 + k);
                    }
                    return CellValue.FromError(Errors.NA);
                }
                string pattern = lookup.Kind == ValueKind.Text ? (lookup.Text ?? "") : null;
                if (pattern != null && Criteria.HasWildcards(pattern))
                {
                    // Con comodines no hay índice: barrido con la misma rutina
                    // que CONTAR.SI. Solo casa contra celdas de texto, como Excel.
                    for (int k = 0; k < limit; k++)
                    {
                        CellValue key = vertical ? ctx.GetCell(r.Sheet, r.Row1 + k, r.Col1)
                                                 : ctx.GetCell(r.Sheet, r.Row1, r.Col1 + k);
                        if (key.IsError || key.Kind != ValueKind.Text) continue;
                        if (!Criteria.WildcardMatch(pattern, key.Text ?? "")) continue;
                        if (vertical) return ctx.GetCell(r.Sheet, r.Row1 + k, r.Col1 + index - 1);
                        return ctx.GetCell(r.Sheet, r.Row1 + index - 1, r.Col1 + k);
                    }
                    return CellValue.FromError(Errors.NA);
                }
                // Búsqueda exacta con índice de primera aparición. La clave ya
                // está redondeada a 15 cifras, así que si no está es #N/A seguro:
                // no hace falta recorrer la tabla otra vez.
                Dictionary<string, int> cache = ctx.LookupIndex(
                    "v|" + (r.Sheet == null ? "" : r.Sheet.Name) + "|" + r.Row1 + "," + r.Col1 +
                    "," + r.Rows + "," + r.Cols + "|" + (vertical ? "c" : "r"),
                    delegate { return BuildLookupIndex(ctx, r, vertical, limit); });
                string lookupKey = EvalUtil.LookupKey(lookup);
                int hit;
                if (lookupKey != null && cache.TryGetValue(lookupKey, out hit))
                {
                    if (vertical) return ctx.GetCell(r.Sheet, r.Row1 + hit, r.Col1 + index - 1);
                    return ctx.GetCell(r.Sheet, r.Row1 + index - 1, r.Col1 + hit);
                }
                return CellValue.FromError(Errors.NA);
            }
            int best = -1;
            for (int k = 0; k < limit; k++)
            {
                CellValue key = vertical ? ctx.GetCell(r.Sheet, r.Row1 + k, r.Col1)
                                         : ctx.GetCell(r.Sheet, r.Row1, r.Col1 + k);
                if (key.IsError) return key;
                {
                    int cmp = EvalUtil.Compare(key, lookup);
                    if (cmp <= 0) best = k;
                    else break;
                }
            }
            if (best < 0) return CellValue.FromError(Errors.NA);
            if (vertical)
                return ctx.GetCell(r.Sheet, r.Row1 + best, r.Col1 + index - 1);
            return ctx.GetCell(r.Sheet, r.Row1 + index - 1, r.Col1 + best);
        }
    }
}