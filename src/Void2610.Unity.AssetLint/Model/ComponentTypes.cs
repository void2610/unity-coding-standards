namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// 部品の型の名前。Unity に組み込みの部品は番号、パッケージの部品はスクリプトの GUID で保存されるので、名前に直す
    /// </summary>
    public static class ComponentTypes
    {
        public const string TRANSFORM = "Transform";
        public const string RECT_TRANSFORM = "RectTransform";
        public const string CANVAS = "Canvas";
        public const string SCRIPT = "MonoBehaviour";

        /// <summary>UI の文字。TextMesh Pro と、uGUI に元からあるもの</summary>
        public static readonly string[] Texts = { "TextMeshProUGUI", "Text" };

        private static readonly Dictionary<int, string> BuiltIn = new()
        {
            [4] = TRANSFORM,
            [20] = "Camera",
            [23] = "MeshRenderer",
            [33] = "MeshFilter",
            [82] = "AudioSource",
            [95] = "Animator",
            [111] = "Animation",
            [114] = SCRIPT,
            [198] = "ParticleSystem",
            [199] = "ParticleSystemRenderer",
            [210] = "SortingGroup",
            [212] = "SpriteRenderer",
            [222] = "CanvasRenderer",
            [223] = CANVAS,
            [224] = RECT_TRANSFORM,
            [225] = "CanvasGroup",
        };

        // CI にはパッケージの .meta が無いので、よく使う部品の GUID を持っておく。GUID は Unity の版が変わっても変わらない
        private static readonly Dictionary<string, string> Packages = new()
        {
            ["fe87c0e1cc204ed48ad3b37840f39efc"] = "Image",
            ["1344c3c82d62a2a41a3576d8abb8e3ea"] = "RawImage",
            ["4e29b1a8efbd4b44bb3f3716e73f07ff"] = "Button",
            ["9085046f02f69544eb97fd06b6048fe2"] = "Toggle",
            ["67db9e8f0e2ae9c40bc1e2b64352a6b4"] = "Slider",
            ["2a4db7a114972834c8e4117be1d82ba3"] = "Scrollbar",
            ["1aa08ab6e0800fa44ae55d278d1423e3"] = "ScrollRect",
            ["31a19414c41e5ae4aae2af33fee712f6"] = "Mask",
            ["3312d7739989d2b4e91e6319e9a96d76"] = "RectMask2D",
            ["30649d3a9faa99c48a7b1166b86bf2a0"] = "HorizontalLayoutGroup",
            ["59f8146938fff824cb5fd77236b75775"] = "VerticalLayoutGroup",
            ["8a8695521f0d02e499659fee002a26c2"] = "GridLayoutGroup",
            ["306cc8c2b49d7114eaa3623786fc2126"] = "LayoutElement",
            ["3245ec927659c4140ac4f8d17403cc18"] = "ContentSizeFitter",
            ["86710e43de46f6f4bac7c8e50813a599"] = "AspectRatioFitter",
            ["0cd44c1031e13a943bb63640046fad76"] = "CanvasScaler",
            ["dc42784cf147c0c48a680349fa168899"] = "GraphicRaycaster",
            ["cfabb0440166ab443bba8876756fdfa9"] = "Shadow",
            ["e19747de3f5aca642ab2be37e372fb86"] = "Outline",
            ["5f7201a12d95ffc409449d95f23cf332"] = "Text",
            ["d199490a83bb2b844b9695cbf13b01ef"] = "InputField",
            ["0d0b652f32a2cc243917e4028fa0f046"] = "Dropdown",
            ["f4688fdb7df04437aeb418b961361dc5"] = "TextMeshProUGUI",
            ["2da0c512f12947e489f739169773d7ca"] = "TMP_InputField",
            ["0bb9714b62a114d45b65f30fc946ea5c"] = "UnmaskRaycastFilter",
            ["7b743370ac3e4ec2a1668f5455a8ef8a"] = "TMP_Dropdown",
            ["56eb0353ae6e5124bb35b17aff880f16"] = "LocalizeStringEvent",
        };

        public static string NameOf(int classId) => BuiltIn.TryGetValue(classId, out var name) ? name : $"!u!{classId}";

        public static string? NameOfPackageScript(string guid) => Packages.GetValueOrDefault(guid);
    }
}
