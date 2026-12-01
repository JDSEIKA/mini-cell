using System;
using System.Collections;
using System.Collections.Generic;

namespace CalcRapido
{
    /// <summary>
    /// Almacén columnar de celdas. Mantiene un mapa ordenado por columna y fila
    /// en lugar de un único diccionario global, de modo que recorrer una columna
    /// o un rango no obliga a revisar todas las celdas de la hoja.
    /// </summary>
    public sealed class CellStore : IDictionary<long, Cell>
    {
        private readonly SortedDictionary<int, SortedDictionary<int, Cell>> _columns =
            new SortedDictionary<int, SortedDictionary<int, Cell>>();
        private int _count;

        private static void Decode(long key, out int row, out int col)
        {
            row = (int)(key >> 14);
            col = (int)(key & 0x3FFF);
        }

        private static long Encode(int row, int col)
        {
            return ((long)row << 14) | (uint)col;
        }

        public Cell this[long key]
        {
            get
            {
                int row, col;
                Decode(key, out row, out col);
                SortedDictionary<int, Cell> column;
                if (!_columns.TryGetValue(col, out column)) return null;
                Cell cell;
                return column.TryGetValue(row, out cell) ? cell : null;
            }
            set
            {
                if (value == null) { Remove(key); return; }
                int row, col;
                Decode(key, out row, out col);
                SortedDictionary<int, Cell> column;
                if (!_columns.TryGetValue(col, out column))
                {
                    column = new SortedDictionary<int, Cell>();
                    _columns[col] = column;
                }
                if (!column.ContainsKey(row)) _count++;
                column[row] = value;
            }
        }

        public int Count { get { return _count; } }
        public bool IsReadOnly { get { return false; } }
        private sealed class KeyView : ICollection<long>
        {
            private readonly CellStore _store;
            public KeyView(CellStore store) { _store = store; }
            public int Count { get { return _store._count; } }
            public bool IsReadOnly { get { return true; } }
            public bool Contains(long item) { return _store.ContainsKey(item); }
            public void CopyTo(long[] array, int arrayIndex)
            {
                foreach (long key in this) array[arrayIndex++] = key;
            }
            public void Add(long item) { throw new NotSupportedException(); }
            public void Clear() { throw new NotSupportedException(); }
            public bool Remove(long item) { throw new NotSupportedException(); }
            public IEnumerator<long> GetEnumerator()
            {
                foreach (KeyValuePair<int, SortedDictionary<int, Cell>> column in _store._columns)
                    foreach (int row in column.Value.Keys)
                        yield return Encode(row, column.Key);
            }
            IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
        }

        private sealed class ValueView : ICollection<Cell>
        {
            private readonly CellStore _store;
            public ValueView(CellStore store) { _store = store; }
            public int Count { get { return _store._count; } }
            public bool IsReadOnly { get { return true; } }
            public bool Contains(Cell item)
            {
                foreach (Cell cell in this) if (ReferenceEquals(cell, item)) return true;
                return false;
            }
            public void CopyTo(Cell[] array, int arrayIndex)
            {
                foreach (Cell cell in this) array[arrayIndex++] = cell;
            }
            public void Add(Cell item) { throw new NotSupportedException(); }
            public void Clear() { throw new NotSupportedException(); }
            public bool Remove(Cell item) { throw new NotSupportedException(); }
            public IEnumerator<Cell> GetEnumerator()
            {
                foreach (KeyValuePair<int, SortedDictionary<int, Cell>> column in _store._columns)
                    foreach (Cell cell in column.Value.Values) yield return cell;
            }
            IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
        }

        public ICollection<long> Keys { get { return new KeyView(this); } }
        public ICollection<Cell> Values { get { return new ValueView(this); } }

        public void ForEachInRange(int row1, int col1, int row2, int col2, Action<Cell> action)
        {
            if (action == null) return;
            if (row1 > row2 || col1 > col2) return;
            foreach (KeyValuePair<int, SortedDictionary<int, Cell>> column in _columns)
            {
                if (column.Key < col1 || column.Key > col2) continue;
                foreach (KeyValuePair<int, Cell> row in column.Value)
                {
                    if (row.Key < row1 || row.Key > row2) continue;
                    action(row.Value);
                }
            }
        }

        public void Add(long key, Cell value)
        {
            if (value == null) throw new ArgumentNullException("value");
            int row, col;
            Decode(key, out row, out col);
            SortedDictionary<int, Cell> column;
            if (!_columns.TryGetValue(col, out column))
            {
                column = new SortedDictionary<int, Cell>();
                _columns[col] = column;
            }
            if (column.ContainsKey(row)) throw new ArgumentException("La celda ya existe.", "key");
            column[row] = value;
            _count++;
        }

        public void Add(KeyValuePair<long, Cell> item) { Add(item.Key, item.Value); }

        public bool ContainsKey(long key)
        {
            int row, col;
            Decode(key, out row, out col);
            SortedDictionary<int, Cell> column;
            return _columns.TryGetValue(col, out column) && column.ContainsKey(row);
        }

        public bool Contains(KeyValuePair<long, Cell> item)
        {
            Cell cell;
            return TryGetValue(item.Key, out cell) && ReferenceEquals(cell, item.Value);
        }

        public bool TryGetValue(long key, out Cell value)
        {
            int row, col;
            Decode(key, out row, out col);
            SortedDictionary<int, Cell> column;
            if (_columns.TryGetValue(col, out column) && column.TryGetValue(row, out value))
                return true;
            value = null;
            return false;
        }

        public bool Remove(long key)
        {
            int row, col;
            Decode(key, out row, out col);
            SortedDictionary<int, Cell> column;
            if (!_columns.TryGetValue(col, out column)) return false;
            if (!column.Remove(row)) return false;
            _count--;
            if (column.Count == 0) _columns.Remove(col);
            return true;
        }

        public bool Remove(KeyValuePair<long, Cell> item)
        {
            Cell cell;
            return TryGetValue(item.Key, out cell) && ReferenceEquals(cell, item.Value) && Remove(item.Key);
        }

        public void Clear()
        {
            _columns.Clear();
            _count = 0;
        }

        public void CopyTo(KeyValuePair<long, Cell>[] array, int arrayIndex)
        {
            if (array == null) throw new ArgumentNullException("array");
            foreach (KeyValuePair<long, Cell> pair in this) array[arrayIndex++] = pair;
        }

        public IEnumerator<KeyValuePair<long, Cell>> GetEnumerator()
        {
            foreach (KeyValuePair<int, SortedDictionary<int, Cell>> column in _columns)
                foreach (KeyValuePair<int, Cell> row in column.Value)
                    yield return new KeyValuePair<long, Cell>(Encode(row.Key, column.Key), row.Value);
        }

        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}
