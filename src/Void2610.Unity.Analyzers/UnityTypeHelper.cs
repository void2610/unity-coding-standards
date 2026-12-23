using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace Void2610.Unity.Analyzers
{
    /// <summary>
    /// 型が Unity のオブジェクトかを判定するヘルパー。dotnet format は Unity を参照せずに走り、Unity の型を解決できないため、名前でも見分ける
    /// </summary>
    internal static class UnityTypeHelper
    {
        // 継承してスクリプトを作る基底。解決できない基底がこの名前なら MonoBehaviour とみなす
        private static readonly HashSet<string> BehaviourBases = new HashSet<string>
        {
            "MonoBehaviour", "UIBehaviour", "Selectable", "Graphic", "MaskableGraphic", "Image", "RawImage", "Button", "Toggle", "Slider",
            "ScrollRect", "LayoutGroup", "TextMeshProUGUI", "TextMeshPro", "TMP_Text", "LifetimeScope", "WindowBase",
        };

        private static readonly HashSet<string> OtherObjectTypes = new HashSet<string>
        {
            "GameObject", "Component", "Behaviour", "Transform", "RectTransform", "ScriptableObject", "StateMachineBehaviour",
            "Sprite", "SpriteAtlas", "Texture", "Texture2D", "RenderTexture", "Material", "Mesh", "Shader", "ComputeShader", "Font", "TMP_FontAsset", "TextAsset",
            "Camera", "Light", "Renderer", "SpriteRenderer", "MeshRenderer", "SkinnedMeshRenderer", "LineRenderer", "TrailRenderer", "SpriteMask", "SortingGroup",
            "Canvas", "CanvasGroup", "CanvasRenderer", "CanvasScaler", "GraphicRaycaster", "EventSystem", "Scrollbar", "TMP_InputField", "TMP_Dropdown", "Mask", "RectMask2D",
            "LayoutElement", "ContentSizeFitter", "HorizontalLayoutGroup", "VerticalLayoutGroup", "GridLayoutGroup",
            "Animator", "Animation", "AnimationClip", "RuntimeAnimatorController", "AudioClip", "AudioSource", "AudioListener", "ParticleSystem",
            "Collider", "BoxCollider", "SphereCollider", "MeshCollider", "Collider2D", "BoxCollider2D", "CircleCollider2D", "PolygonCollider2D", "Rigidbody", "Rigidbody2D",
            "Grid", "Tilemap", "TilemapRenderer", "TileBase", "Tile", "VideoPlayer", "VideoClip", "PlayableDirector", "Volume", "VolumeProfile", "InputActionAsset",
        };

        /// <summary>
        /// UnityEngine.Object の派生か
        /// </summary>
        internal static bool IsUnityObject(ITypeSymbol type)
        {
            for (var current = type; current != null; current = current.BaseType)
            {
                if (current.Name == "Object" && current.SpecialType != SpecialType.System_Object && (current.TypeKind == TypeKind.Error || IsInUnityEngine(current))) return true;
                if (current.TypeKind == TypeKind.Error && (IsBehaviourName(current.Name) || OtherObjectTypes.Contains(current.Name))) return true;
            }

            return false;
        }

        /// <summary>
        /// MonoBehaviour の派生か
        /// </summary>
        internal static bool IsMonoBehaviour(ITypeSymbol type)
        {
            for (var current = type?.BaseType; current != null; current = current.BaseType)
            {
                if (current.Name == "MonoBehaviour") return true;
                if (current.TypeKind == TypeKind.Error && IsBehaviourName(current.Name)) return true;
            }

            return false;
        }

        /// <summary>
        /// ScriptableObject の派生か
        /// </summary>
        internal static bool IsScriptableObject(ITypeSymbol type)
        {
            for (var current = type?.BaseType; current != null; current = current.BaseType)
            {
                if (current.Name.EndsWith("ScriptableObject")) return true;
            }

            return false;
        }

        // SingletonMonoBehaviour<T> のような、別パッケージにある基底も拾う
        private static bool IsBehaviourName(string name) => BehaviourBases.Contains(name) || name.EndsWith("MonoBehaviour");

        private static bool IsInUnityEngine(ITypeSymbol type) => type.ContainingNamespace?.ToDisplayString() == "UnityEngine";
    }
}
