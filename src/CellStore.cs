using System;
using System.Collections;
using System.Collections.Generic;

namespace CalcRapido
{
    /// <summary>Entrada de una celda con sus coordenadas, sin empaquetar la clave.</summary>
    public struct CellEntry
    {
        public readonly int Row;
        public readonly int Col;
        public readonly Cell Cell;

        public CellEntry(int row, int col, Cell cell)
        {
            Row = row; Col = col; Cell = cell;
        }
    }

    /// <summary>
    /// API primaria del almacén: coordenadas, rangos y entradas.
    /// La interfaz IDictionary queda como adaptador de compatibilidad.
    /// </summary>
    public interface IReadOnlyCellStore : IEnumerable<KeyValuePair<long, Cell>>
    {
        int Count { get; }
        int Version { get; }
        Cell Get(int row, int col);
        bool TryGet(int row, int col, out Cell value);
        Cell this[long key] { get; }
        bool TryGetValue(long key, out Cell value);
        bool ContainsKey(long key);
        IEnumerable<long> Keys { get; }
        IEnumerable<Cell> Values { get; }
        IEnumerable<CellEntry> Entries { get; }
        void ForEachInRange(int row1, int col1, int row2, int col2, Action<int, int, Cell> action);
    }

    public interface ICellStore : IReadOnlyCellStore
    {
        void Set(int row, int col, Cell value);
        bool Remove(int row, int col);
        void Clear();
        IDictionary<long, Cell> AsDictionary();
    }

    /// <summary>
    /// Almacén columnar con bloques de 256 filas. Cada columna solo asigna
    /// bloques para las zonas que contienen celdas; las celdas vacías no
    /// consumen una entrada de diccionario ni un bloque.
    /// </summary>
    internal sealed class CellStore : ICellStore, IReadOnlyDictionary<long, Cell>
    {
        private const int BlockBits = 8;
        private const int BlockSize = 1 << BlockBits; // 256
        private const int BlockMask = BlockSize - 1;
        private const int MaxColumns = 16384;

        private sealed class Block
        {
            public readonly Cell[] Cells = new Cell[BlockSize];
            public int Count;
        }

        private sealed class Column
        {
            public readonly SortedDictionary<int, Block> Blocks =
                new SortedDictionary<int, Block>();
            public int Count;

            public Cell Get(int row)
            {
                int block = row >> BlockBits;
                int offset = row & BlockMask;
                Block b;
                return Blocks.TryGetValue(block, out b) ? b.Cells[offset] : null;
            }

            public bool Set(int row, Cell cell)
            {
                int block = row >> BlockBits;
                int offset = row & BlockMask;
                Block b;
                if (!Blocks.TryGetValue(block, out b))
                {
                    b = new Block();
                    Blocks[block] = b;
                }
                bool existed = b.Cells[offset] != null;
                b.Cells[offset] = cell;
                if (!existed) { b.Count++; Count++; }
                return !existed;
            }

            public bool Remove(int row)
            {
                int block = row >> BlockBits;
                int offset = row & BlockMask;
                Block b;
                if (!Blocks.TryGetValue(block, out b) || b.Cells[offset] == null) return false;
                b.Cells[offset] = null;
                b.Count--;
                Count--;
                if (b.Count == 0) Blocks.Remove(block);
                return true;
            }

            public IEnumerable<KeyValuePair<int, Cell>> Enumerate()
            {
                foreach (KeyValuePair<int, Block> block in Blocks)
                {
                    Block b = block.Value;
                    int start = block.Key << BlockBits;
                    for (int i = 0; i < BlockSize; i++)
                        if (b.Cells[i] != null)
                            yield return new KeyValuePair<int, Cell>(start + i, b.Cells[i]);
                }
            }

            public IEnumerable<KeyValuePair<int, Cell>> EnumerateRange(int row1, int row2)
            {
                int firstBlock = row1 >> BlockBits;
                int lastBlock = row2 >> BlockBits;
                foreach (KeyValuePair<int, Block> entry in Blocks)
                {
                    if (entry.Key < firstBlock) continue;
                    if (entry.Key > lastBlock) break;
                    Block b = entry.Value;
                    int start = entry.Key << BlockBits;
                    int from = Math.Max(row1, start);
                    int to = Math.Min(row2, start + BlockSize - 1);
                    for (int row = from; row <= to; row++)
                    {
                        Cell cell = b.Cells[row & BlockMask];
                        if (cell != null) yield return new KeyValuePair<int, Cell>(row, cell);
                    }
                }
            }
        }

        private readonly SortedDictionary<int, Column> _columns =
            new SortedDictionary<int, Column>();
        private int _count;
        private int _version;
        private readonly KeyView _keys;
        private readonly ValueView _values;
        private readonly CellDictionaryAdapter _dictionary;

        public CellStore()
        {
            _keys = new KeyView(this);
            _values = new ValueView(this);
            _dictionary = new CellDictionaryAdapter(this);
        }

        public static long Key(int row, int col)
        {
            return ((long)row << 14) | (uint)col;
        }

        public static void DecodeKey(long key, out int row, out int col)
        {
            row = (int)(key >> 14);
            col = (int)(key & (MaxColumns - 1));
        }

        internal static void Decode(long key, out int row, out int col)
        {
            DecodeKey(key, out row, out col);
        }

        public Cell Get(int row, int col)
        {
            if (row < 0 || col < 0 || col >= MaxColumns) return null;
            Column column;
            return _columns.TryGetValue(col, out column) ? column.Get(row) : null;
        }

        public bool TryGet(int row, int col, out Cell value)
        {
            value = Get(row, col);
            return value != null;
        }

        public void Set(int row, int col, Cell value)
        {
            if (value == null) { Remove(row, col); return; }
            if (row < 0 || col < 0 || col >= MaxColumns)
                throw new ArgumentOutOfRangeException("row/col", "Coordenada de celda fuera de rango.");
            Column column;
            if (!_columns.TryGetValue(col, out column))
            {
                column = new Column();
                _columns[col] = column;
            }
            if (column.Set(row, value)) { _count++; _version++; }
            else _version++;
        }

        public bool Remove(int row, int col)
        {
            if (row < 0 || col < 0 || col >= MaxColumns) return false;
            Column column;
            if (!_columns.TryGetValue(col, out column) || !column.Remove(row)) return false;
            _count--;
            _version++;
            if (column.Count == 0) _columns.Remove(col);
            return true;
        }

        public int Version { get { return _version; } }

        public Cell this[long key]
        {
            get
            {
                int row, col;
                DecodeKey(key, out row, out col);
                return Get(row, col);
            }
            set
            {
                if (value == null) { Remove(key); return; }
                int row, col;
                DecodeKey(key, out row, out col);
                Set(row, col, value);
            }
        }

        public int Count { get { return _count; } }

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
                int version = _store._version;
                foreach (KeyValuePair<int, Column> column in _store._columns)
                    foreach (KeyValuePair<int, Cell> row in column.Value.Enumerate())
                    {
                        if (version != _store._version)
                            throw new InvalidOperationException("La colección cambió durante la enumeración.");
                        yield return Key(row.Key, column.Key);
                    }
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
                int version = _store._version;
                foreach (KeyValuePair<int, Column> column in _store._columns)
                    foreach (KeyValuePair<int, Cell> row in column.Value.Enumerate())
                    {
                        if (version != _store._version)
                            throw new InvalidOperationException("La colección cambió durante la enumeración.");
                        yield return row.Value;
                    }
            }
            IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
        }

        public ICollection<long> Keys { get { return _keys; } }
        public ICollection<Cell> Values { get { return _values; } }

        IEnumerable<long> IReadOnlyDictionary<long, Cell>.Keys { get { return _keys; } }
        IEnumerable<Cell> IReadOnlyDictionary<long, Cell>.Values { get { return _values; } }
        IEnumerable<long> IReadOnlyCellStore.Keys { get { return _keys; } }
        IEnumerable<Cell> IReadOnlyCellStore.Values { get { return _values; } }

        public void ForEachInRange(int row1, int col1, int row2, int col2, Action<Cell> action)
        {
            if (action == null) return;
            ForEachInRange(row1, col1, row2, col2, delegate(int row, int col, Cell cell) { action(cell); });
        }

        public IEnumerable<CellEntry> Entries
        {
            get
            {
                int version = _version;
                foreach (KeyValuePair<int, Column> column in _columns)
                    foreach (KeyValuePair<int, Cell> row in column.Value.Enumerate())
                    {
                        if (version != _version)
                            throw new InvalidOperationException("La colección cambió durante la enumeración.");
                        yield return new CellEntry(row.Key, column.Key, row.Value);
                    }
            }
        }

        public IDictionary<long, Cell> AsDictionary()
        {
            return _dictionary;
        }

        public void ForEachInRange(int row1, int col1, int row2, int col2,
                                   Action<int, int, Cell> action)
        {
            if (action == null || row1 > row2 || col1 > col2) return;
            foreach (KeyValuePair<int, Column> column in _columns)
            {
                if (column.Key < col1 || column.Key > col2) continue;
                foreach (KeyValuePair<int, Cell> row in column.Value.EnumerateRange(row1, row2))
                    action(row.Key, column.Key, row.Value);
            }
        }

        public void Add(long key, Cell value)
        {
            if (value == null) throw new ArgumentNullException("value");
            int row, col;
            Decode(key, out row, out col);
            if (row < 0 || col < 0 || col >= MaxColumns)
                throw new ArgumentOutOfRangeException("key", "Coordenada de celda fuera de rango.");
            Column column;
            if (!_columns.TryGetValue(col, out column))
            {
                column = new Column();
                _columns[col] = column;
            }
            if (!column.Set(row, value)) throw new ArgumentException("La celda ya existe.", "key");
            _count++;
            _version++;
        }

        public void Add(KeyValuePair<long, Cell> item) { Add(item.Key, item.Value); }

        public bool ContainsKey(long key)
        {
            int row, col;
            Decode(key, out row, out col);
            Column column;
            return _columns.TryGetValue(col, out column) && column.Get(row) != null;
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
            Column column;
            value = _columns.TryGetValue(col, out column) ? column.Get(row) : null;
            return value != null;
        }

        public bool Remove(long key)
        {
            int row, col;
            Decode(key, out row, out col);
            Column column;
            if (!_columns.TryGetValue(col, out column) || !column.Remove(row)) return false;
            _count--;
            _version++;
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
            _version++;
        }

        public void CopyTo(KeyValuePair<long, Cell>[] array, int arrayIndex)
        {
            if (array == null) throw new ArgumentNullException("array");
            if (arrayIndex < 0 || arrayIndex > array.Length) throw new ArgumentOutOfRangeException("arrayIndex");
            if (array.Length - arrayIndex < _count) throw new ArgumentException("El destino es demasiado pequeño.", "array");
            foreach (KeyValuePair<long, Cell> pair in this) array[arrayIndex++] = pair;
        }

        public IEnumerator<KeyValuePair<long, Cell>> GetEnumerator()
        {
            int version = _version;
            foreach (KeyValuePair<int, Column> column in _columns)
                foreach (KeyValuePair<int, Cell> row in column.Value.Enumerate())
                {
                    if (version != _version)
                        throw new InvalidOperationException("La colección cambió durante la enumeración.");
                    yield return new KeyValuePair<long, Cell>(Key(row.Key, column.Key), row.Value);
                }
        }

        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }

    /// <summary>Adaptador IDictionary de compatibilidad sobre la API por coordenadas.</summary>
    internal sealed class CellDictionaryAdapter : IDictionary<long, Cell>
    {
        private readonly CellStore _store;
        public CellDictionaryAdapter(CellStore store) { _store = store; }
        public Cell this[long key]
        {
            get
            {
                int row, col;
                CellStore.DecodeKey(key, out row, out col);
                return _store.Get(row, col);
            }
            set
            {
                int row, col;
                CellStore.DecodeKey(key, out row, out col);
                _store.Set(row, col, value);
            }
        }
        public int Count { get { return _store.Count; } }
        public bool IsReadOnly { get { return false; } }
        public ICollection<long> Keys { get { return _store.Keys; } }
        public ICollection<Cell> Values { get { return _store.Values; } }
        public void Add(long key, Cell value) { _store.Add(key, value); }
        public void Add(KeyValuePair<long, Cell> item) { _store.Add(item.Key, item.Value); }
        public bool ContainsKey(long key) { return _store.ContainsKey(key); }
        public bool Contains(KeyValuePair<long, Cell> item) { return _store.Contains(item); }
        public bool TryGetValue(long key, out Cell value) { return _store.TryGetValue(key, out value); }
        public bool Remove(long key) { return _store.Remove(key); }
        public bool Remove(KeyValuePair<long, Cell> item) { return _store.Remove(item); }
        public void Clear() { _store.Clear(); }
        public void CopyTo(KeyValuePair<long, Cell>[] array, int arrayIndex)
        {
            _store.CopyTo(array, arrayIndex);
        }
        public IEnumerator<KeyValuePair<long, Cell>> GetEnumerator()
        {
            return _store.GetEnumerator();
        }
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }

}