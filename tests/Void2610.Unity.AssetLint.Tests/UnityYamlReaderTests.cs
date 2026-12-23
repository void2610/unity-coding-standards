using Void2610.Unity.AssetLint.Yaml;
using Xunit;

namespace Void2610.Unity.AssetLint.Tests
{
    public class UnityYamlReaderTests
    {
        [Fact]
        public void 値をpropertyPathで引ける()
        {
            var source = Assert.Single(UnityYamlReader.Read("""
                %YAML 1.1
                --- !u!114 &-42
                MonoBehaviour:
                  m_Name: 'a: b'
                  m_AnchorMin: {x: 0, y: 0.5}
                  m_Empty: 
                  m_Children:
                  - {fileID: 11}
                  - {fileID: 12}
                  m_None: []
                  entries:
                  - key: first
                    nested:
                      value: 1
                  - key: second
                  names:
                  - 一つ目
                  m_After: 3
                """));

            Assert.Equal((114, -42L, false, 2), (source.ClassId, source.FileId, source.IsStripped, source.Line));
            Assert.Equal("a: b", source.Get("m_Name"));
            Assert.Equal("0.5", source.Get("m_AnchorMin.y"));
            Assert.Equal(5, source.LineOf("m_AnchorMin.y"));
            Assert.Equal("", source.Get("m_Empty"));
            Assert.Equal("12", source.Get("m_Children.Array.data[1].fileID"));
            Assert.Equal("1", source.Get("entries.Array.data[0].nested.value"));
            Assert.Equal("second", source.Get("entries.Array.data[1].key"));
            Assert.Equal("一つ目", source.Get("names.Array.data[0]"));
            Assert.Equal(2, source.GetElements("entries").Count());
            Assert.Equal("3", source.Get("m_After"));
            Assert.Null(source.Get("m_Missing"));
        }

        [Fact]
        public void 折り返された値を1つにつなぐ()
        {
            var source = Assert.Single(UnityYamlReader.Read("""
                --- !u!1001 &1
                PrefabInstance:
                  m_Text: 長い文の
                    続き
                  m_Target: {fileID: 7, guid: abc,
                    type: 3}
                  m_After: 1
                """));

            Assert.Equal("長い文の 続き", source.Get("m_Text"));
            Assert.Equal(new UnityReference(7, "abc"), source.GetReference("m_Target"));
            Assert.Equal("1", source.Get("m_After"));
        }

        [Fact]
        public void 符号化された文字を元に戻す()
        {
            var source = Assert.Single(UnityYamlReader.Read("""
                --- !u!1 &1
                GameObject:
                  m_Name: "\u5EAD\u5C0F\u4EBA \"A\""
                  m_Text: "\u5EAD\u5C0F\
                    \u4EBA"
                  m_Tag: 'it''s'
                """));

            Assert.Equal("庭小人 \"A\"", source.Get("m_Name"));
            Assert.Equal("庭小人", source.Get("m_Text"));
            Assert.Equal("it's", source.Get("m_Tag"));
        }

        [Fact]
        public void 値を持たないオブジェクトを見分ける()
        {
            var sources = UnityYamlReader.Read("--- !u!224 &1 stripped\nRectTransform:\n  m_PrefabInstance: {fileID: 2}\n--- !u!1 &3\nGameObject:\n  m_Name: A\n");

            Assert.Equal(new[] { true, false }, sources.Select(source => source.IsStripped));
        }
    }
}
