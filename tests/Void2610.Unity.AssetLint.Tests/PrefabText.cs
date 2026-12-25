using System.Globalization;
using System.Text;

namespace Void2610.Unity.AssetLint.Tests
{
    /// <summary>
    /// テスト用の Prefab やシーンの中身を、Unity が書き出すのと同じ形で組み立てる
    /// </summary>
    internal sealed class PrefabText
    {
        private static readonly Dictionary<string, int> BuiltIn = new() { ["Canvas"] = 223, ["CanvasGroup"] = 225 };
        private static readonly Dictionary<string, string> Scripts = new()
        {
            ["AspectRatioFitter"] = "86710e43de46f6f4bac7c8e50813a599",
            ["Button"] = "4e29b1a8efbd4b44bb3f3716e73f07ff",
            ["CanvasScaler"] = "0cd44c1031e13a943bb63640046fad76",
            ["ContentSizeFitter"] = "3245ec927659c4140ac4f8d17403cc18",
            ["Image"] = "fe87c0e1cc204ed48ad3b37840f39efc",
            ["InputField"] = "d199490a83bb2b844b9695cbf13b01ef",
            ["HorizontalLayoutGroup"] = "30649d3a9faa99c48a7b1166b86bf2a0",
            ["LayoutElement"] = "306cc8c2b49d7114eaa3623786fc2126",
            ["LocalizeStringEvent"] = "56eb0353ae6e5124bb35b17aff880f16",
            ["Scrollbar"] = "2a4db7a114972834c8e4117be1d82ba3",
            ["ScrollRect"] = "1aa08ab6e0800fa44ae55d278d1423e3",
            ["Slider"] = "67db9e8f0e2ae9c40bc1e2b64352a6b4",
            ["Text"] = "5f7201a12d95ffc409449d95f23cf332",
            ["TextMeshProUGUI"] = "f4688fdb7df04437aeb418b961361dc5",
        };

        private static long idCount;

        private readonly Dictionary<long, long> _gameObjects = new();
        private readonly List<(long Child, long Parent)> _parents = new();
        private readonly StringBuilder _text = new("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");

        /// <summary>オブジェクトを足し、その RectTransform の ID を返す</summary>
        public long Add(string name, long parent = 0, string min = "0.5, 0.5", string max = "0.5, 0.5", string pivot = "0.5, 0.5", string scale = "1, 1, 1", string position = "0, 0", string size = "100, 50", int z = 0, bool active = true)
        {
            var gameObject = NewId();
            var rect = NewId();
            _gameObjects[rect] = gameObject;
            _parents.Add((rect, parent));
            _text.Append($"--- !u!1 &{gameObject}\nGameObject:\n  m_ObjectHideFlags: 0\n  m_Component:\n  - component: {{fileID: {rect}}}\n  m_Layer: 5\n  m_Name: {name}\n  m_IsActive: {(active ? 1 : 0)}\n");
            _text.Append($"--- !u!224 &{rect}\nRectTransform:\n  m_GameObject: {{fileID: {gameObject}}}\n  m_LocalPosition: {{x: 0, y: 0, z: {z}}}\n  m_LocalScale: {Vector(scale)}\n  m_Children: #{rect}#\n  m_Father: {{fileID: {parent}}}\n");
            _text.Append($"  m_AnchorMin: {Vector(min)}\n  m_AnchorMax: {Vector(max)}\n  m_AnchoredPosition: {Vector(position)}\n  m_SizeDelta: {Vector(size)}\n  m_Pivot: {Vector(pivot)}\n");
            return rect;
        }

        /// <summary>RectTransform の付いている GameObject の ID</summary>
        public long GameObjectOf(long rect) => _gameObjects[rect];

        /// <summary>RectTransform と同じオブジェクトに部品を足す。型の名前か、自作のスクリプトの GUID で指す</summary>
        public PrefabText With(long rect, string typeName, string properties = "") => With(rect, typeName, properties, out _);

        public PrefabText With(long rect, string typeName, string properties, out long id)
        {
            id = NewId();
            var header = BuiltIn.TryGetValue(typeName, out var classId) ? $"--- !u!{classId} &{id}\n{typeName}:\n" : $"--- !u!114 &{id}\nMonoBehaviour:\n  m_Script: {{fileID: 11500000, guid: {Scripts.GetValueOrDefault(typeName, typeName)}, type: 3}}\n";
            _text.Append(header).Append($"  m_GameObject: {{fileID: {_gameObjects[rect]}}}\n");
            if (properties.Length > 0) _text.Append($"  {properties}\n");
            return this;
        }

        /// <summary>入れ子の Prefab を足し、その ID を返す。overrides は (元の Prefab のオブジェクト, propertyPath, 値)</summary>
        public long AddInstance(string guid, long parent, params (long Target, string Path, string Value)[] overrides) => AddInstance(guid, parent, 0, overrides);

        /// <summary>入れ子の Prefab を、元の Prefab のオブジェクトか部品を 1 つ外して足す</summary>
        public long AddInstance(string guid, long parent, long removed, params (long Target, string Path, string Value)[] overrides)
        {
            var id = NewId();
            _text.Append($"--- !u!1001 &{id}\nPrefabInstance:\n  m_ObjectHideFlags: 0\n  m_Modification:\n    serializedVersion: 3\n    m_TransformParent: {{fileID: {parent}}}\n    m_Modifications:{(overrides.Length == 0 ? " []" : "")}\n");
            foreach (var (target, path, value) in overrides)
                _text.Append($"    - target: {{fileID: {target}, guid: {guid},\n        type: 3}}\n      propertyPath: {path}\n      value: {value}\n      objectReference: {{fileID: 0}}\n");
            _text.Append($"    m_RemovedComponents: []\n    m_RemovedGameObjects:{(removed == 0 ? " []" : $"\n    - {{fileID: {removed}, guid: {guid}, type: 3}}")}\n  m_SourcePrefab: {{fileID: 100100000, guid: {guid}, type: 3}}\n");
            return id;
        }

        /// <summary>入れ子の Prefab の中のオブジェクトの、このファイルでの ID</summary>
        public static long LocalId(long instance, long original) => instance ^ original;

        /// <summary>入れ子の Prefab の中の RectTransform を指すオブジェクトを、シーンと同じく式で決まらない ID で足す</summary>
        public long AddStripped(string guid, long original, long instance)
        {
            var id = NewId();
            _text.Append($"--- !u!224 &{id} stripped\nRectTransform:\n  m_CorrespondingSourceObject: {{fileID: {original}, guid: {guid}, type: 3}}\n  m_PrefabInstance: {{fileID: {instance}}}\n  m_PrefabAsset: {{fileID: 0}}\n");
            return id;
        }

        public override string ToString()
        {
            var text = _text.ToString();
            foreach (var rect in _gameObjects.Keys)
            {
                var children = _parents.Where(pair => pair.Parent == rect).Select(pair => $"\n  - {{fileID: {pair.Child}}}").ToList();
                text = text.Replace($" #{rect}#", children.Count == 0 ? " []" : string.Concat(children));
            }
            return text;
        }

        // 入れ子の Prefab の ID は排他的論理和で決まるので、続き番号だと別のオブジェクトと重なる
        private static long NewId() => unchecked(Interlocked.Increment(ref idCount) * -7046029254386353131L) & long.MaxValue;

        private static string Vector(string values)
        {
            var parts = values.Split(',').Select(part => float.Parse(part, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)).ToArray();
            return "{" + string.Join(", ", parts.Zip("xyz", (value, axis) => $"{axis}: {value}")) + "}";
        }
    }
}
