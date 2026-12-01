using System;
using System.Collections.Generic;

namespace CalcRapido
{
    /// <summary>
    /// Programa plano (RPN) de una fórmula. La compilación recorre el AST una
    /// sola vez; la evaluación usa una pila explícita, sin recursión por nodo.
    /// Las funciones perezosas (IF, LET, FILTER...) vuelven al AST para no
    /// cambiar su semántica.
    /// </summary>
    internal sealed class FormulaProgram
    {
        private enum Op
        {
            Value, Ref, Range, Name, Unary, Percent, Binary, Function, Array
        }

        private sealed class Instruction
        {
            public Op Code;
            public CellValue Value;
            public string Text;
            public string SheetName;
            public string EndSheetName;
            public int Row;
            public int Col;
            public int Row1, Col1, Row2, Col2;
            public int ArgCount;
        }

        private readonly List<Instruction> _instructions = new List<Instruction>();

        private static readonly HashSet<string> LazyFunctions =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "IF", "SI", "IFS", "SWITCH", "IFERROR", "SI.ERROR", "IFNA", "SI.ND",
                "CHOOSE", "ELEGIR", "LET", "FILTER", "FILTRAR", "SORT", "ORDENAR",
                "SORTBY", "UNIQUE", "UNICOS", "SEQUENCE", "SECUENCIA", "TAKE",
                "TOMAR", "DROP", "DESCARTAR", "HSTACK", "VSTACK", "EXPAND",
                "INDIRECT", "INDIRECTO", "OFFSET", "DESREF", "LAMBDA",
                "ROW", "FILA", "COLUMN", "COLUMNA", "COLUMNS", "COLUMNAS",
                "ROWS", "FILAS", "CELL", "CELDA", "INFO", "ISREF", "ESREF",
                "FORMULATEXT", "FORMULATEXTO", "ISFORMULA", "ESFORMULA",
                "SHEET", "HOJA", "SHEETS", "HOJAS"
            };

        public static FormulaProgram Compile(FormulaNode root)
        {
            FormulaProgram program = new FormulaProgram();
            return program.Emit(root) ? program : null;
        }

        private bool Emit(FormulaNode node)
        {
            if (node == null) return false;
            NumberNode number = node as NumberNode;
            if (number != null) { Push(Op.Value, CellValue.FromNumber(number.Value)); return true; }
            TextNode text = node as TextNode;
            if (text != null) { Push(Op.Value, CellValue.FromText(text.Value)); return true; }
            BoolNode boolean = node as BoolNode;
            if (boolean != null) { Push(Op.Value, CellValue.FromBool(boolean.Value)); return true; }
            ErrorNode error = node as ErrorNode;
            if (error != null) { Push(Op.Value, CellValue.FromError(error.Value)); return true; }
            MissingNode missing = node as MissingNode;
            if (missing != null) { Push(Op.Value, CellValue.Empty); return true; }
            RefNode reference = node as RefNode;
            if (reference != null)
            {
                _instructions.Add(new Instruction
                {
                    Code = Op.Ref, SheetName = reference.SheetName,
                    Row = reference.Row, Col = reference.Col
                });
                return true;
            }
            RangeNode range = node as RangeNode;
            if (range != null)
            {
                _instructions.Add(new Instruction
                {
                    Code = Op.Range, SheetName = range.SheetName,
                    EndSheetName = range.EndSheetName,
                    Row1 = range.R1, Col1 = range.C1, Row2 = range.R2, Col2 = range.C2
                });
                return true;
            }
            NameNode name = node as NameNode;
            if (name != null)
            {
                _instructions.Add(new Instruction { Code = Op.Name, Text = name.Name });
                return true;
            }
            UnaryNode unary = node as UnaryNode;
            if (unary != null && Emit(unary.Operand))
            {
                _instructions.Add(new Instruction { Code = Op.Unary, Text = unary.Operator });
                return true;
            }
            PercentNode percent = node as PercentNode;
            if (percent != null && Emit(percent.Operand))
            {
                _instructions.Add(new Instruction { Code = Op.Percent });
                return true;
            }
            BinaryNode binary = node as BinaryNode;
            if (binary != null)
            {
                if (!Emit(binary.Left)) return false;
                if (!Emit(binary.Right)) return false;
                _instructions.Add(new Instruction { Code = Op.Binary, Text = binary.Operator });
                return true;
            }
            ArrayNode array = node as ArrayNode;
            if (array != null)
            {
                Push(Op.Value, array.Eval(null));
                return true;
            }
            FunctionNode function = node as FunctionNode;
            if (function != null)
            {
                if (LazyFunctions.Contains(function.Name ?? "")) return false;
                foreach (FormulaNode argument in function.Args)
                    if (!Emit(argument)) return false;
                _instructions.Add(new Instruction
                {
                    Code = Op.Function, Text = function.Name, ArgCount = function.Args.Count
                });
                return true;
            }
            return false;
        }

        private void Push(Op code, CellValue value)
        {
            _instructions.Add(new Instruction { Code = code, Value = value });
        }

        public CellValue Evaluate(EvalContext ctx)
        {
            List<CellValue> stack = new List<CellValue>(8);
            foreach (Instruction instruction in _instructions)
            {
                switch (instruction.Code)
                {
                    case Op.Value:
                    case Op.Array:
                        stack.Add(instruction.Value);
                        break;
                    case Op.Ref:
                    {
                        Sheet sheet = ctx.ResolveSheet(instruction.SheetName);
                        if (sheet == null) { stack.Add(CellValue.FromError(Errors.Ref)); break; }
                        stack.Add(ctx.GetCell(sheet, instruction.Row, instruction.Col));
                        break;
                    }
                    case Op.Range:
                    {
                        Sheet sheet = ctx.ResolveSheet(instruction.SheetName);
                        if (sheet == null) { stack.Add(CellValue.FromError(Errors.Ref)); break; }
                        if (!string.IsNullOrEmpty(instruction.EndSheetName) &&
                            ctx.ResolveSheet(instruction.EndSheetName) != sheet)
                        {
                            stack.Add(CellValue.FromError(Errors.Ref));
                            break;
                        }
                        stack.Add(CellValue.FromRange(new RangeRef(sheet, instruction.Row1,
                            instruction.Col1, instruction.Row2, instruction.Col2)));
                        break;
                    }
                    case Op.Name:
                        stack.Add(ctx.EvaluateName(instruction.Text));
                        break;
                    case Op.Unary:
                    {
                        CellValue value = Pop(stack);
                        CellValue err = CellValue.Empty;
                        double number;
                        if (!EvalUtil.TryNumber(value, ctx, out number, out err))
                            stack.Add(err);
                        else
                            stack.Add(CellValue.FromNumber(instruction.Text == "-" ? -number : number));
                        break;
                    }
                    case Op.Percent:
                    {
                        CellValue value = Pop(stack);
                        CellValue err = CellValue.Empty;
                        double number;
                        if (!EvalUtil.TryNumber(value, ctx, out number, out err))
                            stack.Add(err);
                        else stack.Add(CellValue.FromNumber(number / 100.0));
                        break;
                    }
                    case Op.Binary:
                    {
                        CellValue b = Pop(stack);
                        CellValue a = Pop(stack);
                        stack.Add(BinaryNode.EvaluateValues(instruction.Text, a, b, ctx));
                        break;
                    }
                    case Op.Function:
                    {
                        int count = instruction.ArgCount;
                        if (stack.Count < count) { stack.Add(CellValue.FromError(Errors.Value)); break; }
                        List<FormulaNode> args = new List<FormulaNode>(count);
                        for (int i = 0; i < count; i++)
                            args.Add(new ConstantNode(stack[stack.Count - count + i]));
                        stack.RemoveRange(stack.Count - count, count);
                        stack.Add(Builtins.Invoke(new FunctionNode(instruction.Text, args), ctx));
                        break;
                    }
                }
            }
            return stack.Count == 0 ? CellValue.Empty : stack[stack.Count - 1];
        }

        private static CellValue Pop(List<CellValue> stack)
        {
            if (stack.Count == 0) return CellValue.FromError(Errors.Value);
            CellValue value = stack[stack.Count - 1];
            stack.RemoveAt(stack.Count - 1);
            return value;
        }
    }
}
