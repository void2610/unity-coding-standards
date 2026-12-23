using System.Text.RegularExpressions;

namespace Void2610.Unity.AssetLint.Yaml
{
    /// <summary>
    /// オブジェクト 1 つ分の行を、propertyPath から値への平らな表にする
    /// </summary>
    internal sealed class BlockReader
    {
        private readonly string[] _lines;
        private readonly int _end;
        private readonly Dictionary<string, UnityValue> _values = new();
        private int _index;

        public BlockReader(string[] lines, int start, int end)
        {
            _lines = lines;
            _index = start;
            _end = end;
        }

        public Dictionary<string, UnityValue> Read()
        {
            if (_index < _end) ReadMapping(IndentOf(_lines[_index]), "");
            return _values;
        }

        private static int IndentOf(string line)
        {
            var indent = 0;
            while (indent < line.Length && line[indent] == ' ') indent++;
            return indent;
        }

        private static bool IsItem(string line, int indent) => line.Length > indent && line[indent] == '-' && (line.Length == indent + 1 || line[indent + 1] == ' ');

        private void ReadMapping(int indent, string prefix)
        {
            while (_index < _end)
            {
                var line = _lines[_index];
                if (line.Length == 0)
                {
                    _index++;
                    continue;
                }
                if (IndentOf(line) != indent || IsItem(line, indent)) return;
                ReadEntry(line[indent..], indent, prefix);
            }
        }

        // 「名前: 値」の 1 組を読む。値が次の行から始まる入れ子や配列なら、その中まで読む
        private void ReadEntry(string entry, int indent, string prefix)
        {
            var separator = entry.IndexOf(':');
            if (separator < 0)
            {
                _index++;
                return;
            }
            var path = prefix + entry[..separator];
            var rest = entry[(separator + 1)..].Trim();
            if (rest.Length > 0)
            {
                ReadValue(rest, indent, path);
                return;
            }

            var line = ++_index;
            if (_index < _end)
            {
                var next = _lines[_index];
                var nextIndent = IndentOf(next);
                // Unity は配列の要素を、名前と同じ深さの「- 」で書く
                if (nextIndent >= indent && IsItem(next, nextIndent))
                {
                    ReadSequence(nextIndent, path);
                    return;
                }
                if (nextIndent > indent)
                {
                    ReadMapping(nextIndent, path + ".");
                    return;
                }
            }
            _values[path] = new UnityValue("", line);
        }

        private void ReadSequence(int indent, string path)
        {
            var line = _index + 1;
            var size = 0;
            for (; _index < _end && IndentOf(_lines[_index]) == indent && IsItem(_lines[_index], indent); size++)
            {
                var item = _lines[_index][(indent + 1)..].TrimStart();
                var itemPath = $"{path}.Array.data[{size}]";
                if (item.Length == 0 || item[0] is '{' or '[' or '"' or '\'' || !item.Contains(": ") && !item.EndsWith(':'))
                {
                    ReadValue(item, indent, itemPath);
                    continue;
                }
                // 「- 名前: 値」は、要素の中の最初の 1 組。続きは「- 」の分だけ深い
                ReadEntry(item, indent + 2, itemPath + ".");
                ReadMapping(indent + 2, itemPath + ".");
            }
            _values[path + ".Array.size"] = new UnityValue(size.ToString(), line);
        }

        private void ReadValue(string value, int indent, string path)
        {
            var line = _index + 1;
            _index++;
            if (value.Length == 0)
            {
                _values[path] = new UnityValue("", line);
                return;
            }
            // 長い値は、深くした次の行へ折り返される。「\」で終わる行は、空白を挟まずに続く
            while (_index < _end && (IsOpen(value) || value[0] is not ('{' or '[' or '"' or '\'')) && _lines[_index].Length > 0 && IndentOf(_lines[_index]) > indent)
            {
                var next = _lines[_index++].Trim();
                value = value[0] == '"' && value.EndsWith('\\') ? value[..^1] + next : value + " " + next;
            }
            if (value.StartsWith('{')) ReadFlow(value, path, line);
            else _values[path] = new UnityValue(Unquote(value), line);
        }

        private static bool IsOpen(string value) => value[0] switch
        {
            '{' => !value.EndsWith('}'),
            '[' => !value.EndsWith(']'),
            '"' => value.Length < 2 || !value.EndsWith('"') || value.EndsWith("\\\""),
            '\'' => value.Length < 2 || !value.EndsWith('\''),
            _ => false,
        };

        // 日本語などは "\u5EAD" の形で書かれる
        private static string Unquote(string value)
        {
            if (value.Length < 2 || value[0] != value[^1]) return value;

            return value[0] switch
            {
                '"' => Regex.Unescape(value[1..^1]),
                '\'' => value[1..^1].Replace("''", "'"),
                _ => value,
            };
        }

        // 「{x: 0, y: 1}」のように 1 行に書かれた組。中の入れ子は Unity が書かないので扱わない
        private void ReadFlow(string value, string path, int line)
        {
            foreach (var pair in value[1..^1].Split(','))
            {
                var separator = pair.IndexOf(':');
                if (separator > 0) _values[$"{path}.{pair[..separator].Trim()}"] = new UnityValue(Unquote(pair[(separator + 1)..].Trim()), line);
            }
        }
    }
}
