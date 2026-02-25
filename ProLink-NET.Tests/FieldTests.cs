using System;
using System.IO;
using Xunit;
using ProLink_NET.DbServer;

namespace ProLink_NET.Tests
{
    public class FieldTests
    {
        [Fact]
        public void NumberField_SerializeDeserialize_Roundtrip()
        {
            var field = new NumberField(0xDEADBEEF);

            using var ms = new MemoryStream();
            field.WriteTo(ms);

            ms.Position = 0;
            var deserialized = Field.ReadFrom(ms);

            Assert.IsType<NumberField>(deserialized);
            var numField = (NumberField)deserialized;
            Assert.Equal(0xDEADBEEFu, numField.Value);
        }

        [Fact]
        public void NumberField_Size_Is8()
        {
            Assert.Equal(8, new NumberField(42).GetSize());
        }

        [Fact]
        public void NumberField_Tag_IsCorrect()
        {
            Assert.Equal(Field.Tags.Number, new NumberField(0).Tag);
        }

        [Fact]
        public void NumberField_Equality()
        {
            Assert.Equal(new NumberField(42), new NumberField(42));
            Assert.NotEqual(new NumberField(42), new NumberField(43));
        }

        [Fact]
        public void StringField_SerializeDeserialize_Roundtrip()
        {
            var field = new StringField("Hello, ProLink!");

            using var ms = new MemoryStream();
            field.WriteTo(ms);

            ms.Position = 0;
            var deserialized = Field.ReadFrom(ms);

            Assert.IsType<StringField>(deserialized);
            var strField = (StringField)deserialized;
            Assert.Equal("Hello, ProLink!", strField.Value);
        }

        [Fact]
        public void StringField_EmptyString()
        {
            var field = new StringField("");

            using var ms = new MemoryStream();
            field.WriteTo(ms);

            ms.Position = 0;
            var deserialized = Field.ReadFrom(ms);

            Assert.IsType<StringField>(deserialized);
            Assert.Equal("", ((StringField)deserialized).Value);
        }

        [Fact]
        public void StringField_UnicodeCharacters()
        {
            var field = new StringField("日本語テスト");

            using var ms = new MemoryStream();
            field.WriteTo(ms);

            ms.Position = 0;
            var deserialized = Field.ReadFrom(ms);

            Assert.IsType<StringField>(deserialized);
            Assert.Equal("日本語テスト", ((StringField)deserialized).Value);
        }

        [Fact]
        public void StringField_Tag_IsCorrect()
        {
            Assert.Equal(Field.Tags.String, new StringField("test").Tag);
        }

        [Fact]
        public void StringField_Equality()
        {
            Assert.Equal(new StringField("abc"), new StringField("abc"));
            Assert.NotEqual(new StringField("abc"), new StringField("xyz"));
        }

        [Fact]
        public void BinaryField_SerializeDeserialize_Roundtrip()
        {
            byte[] testData = { 0x01, 0x02, 0x03, 0xFF, 0xFE, 0xFD };
            var field = new BinaryField(testData);

            using var ms = new MemoryStream();
            field.WriteTo(ms);

            ms.Position = 0;
            var deserialized = Field.ReadFrom(ms);

            Assert.IsType<BinaryField>(deserialized);
            var binField = (BinaryField)deserialized;
            Assert.Equal(testData, binField.Value);
        }

        [Fact]
        public void BinaryField_EmptyData()
        {
            var field = new BinaryField(Array.Empty<byte>());

            using var ms = new MemoryStream();
            field.WriteTo(ms);

            ms.Position = 0;
            var deserialized = Field.ReadFrom(ms);

            Assert.IsType<BinaryField>(deserialized);
            Assert.Empty(((BinaryField)deserialized).Value);
        }

        [Fact]
        public void BinaryField_Tag_IsCorrect()
        {
            Assert.Equal(Field.Tags.Binary, new BinaryField(new byte[1]).Tag);
        }

        [Fact]
        public void BinaryField_Equality()
        {
            byte[] data = { 1, 2, 3 };
            Assert.Equal(new BinaryField(data), new BinaryField(new byte[] { 1, 2, 3 }));
            Assert.NotEqual(new BinaryField(data), new BinaryField(new byte[] { 1, 2, 4 }));
        }

        [Fact]
        public void ReadFrom_UnknownTag_Throws()
        {
            using var ms = new MemoryStream(new byte[] { 0xFF, 0x00, 0x00, 0x00 });
            Assert.Throws<InvalidDataException>(() => Field.ReadFrom(ms));
        }

        [Fact]
        public void BinaryField_LargeData()
        {
            var largeData = new byte[10000];
            new Random(42).NextBytes(largeData);
            var field = new BinaryField(largeData);

            using var ms = new MemoryStream();
            field.WriteTo(ms);

            ms.Position = 0;
            var deserialized = (BinaryField)Field.ReadFrom(ms);
            Assert.Equal(largeData, deserialized.Value);
        }
    }
}
