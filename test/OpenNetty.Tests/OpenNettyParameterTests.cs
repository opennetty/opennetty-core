/*
 * Licensed under the Apache License, Version 2.0 (http://www.apache.org/licenses/LICENSE-2.0)
 * See https://github.com/opennetty/opennetty-core for more information concerning
 * the license and the contributors participating to this project.
 */

using System.Buffers;
using System.Text;
using Xunit;

namespace OpenNetty.Tests;

public sealed class OpenNettyParameterTests
{
    [Fact]
    public void Constructor_NullValue_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>("value", () => new OpenNettyParameter(null!));
    }

    [Theory]
    [InlineData("a")]
    [InlineData("1a")]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData(" 1")]
    [InlineData("1#2")]
    [InlineData("1*2")]
    [InlineData("\u0661")]
    public void Constructor_ValueContainingNonAsciiDigits_ThrowsArgumentException(string value)
    {
        var exception = Assert.Throws<ArgumentException>("value", () => new OpenNettyParameter(value));

        Assert.StartsWith(SR.GetResourceString(SR.ID0004), exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("0123456789")]
    public void Constructor_ValidValue_SetsValue(string value)
    {
        var parameter = new OpenNettyParameter(value);

        Assert.Equal(value, parameter.Value);
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("0", false)]
    [InlineData("12", false)]
    public void IsEmpty_ReturnsTrueOnlyForEmptyValues(string value, bool expected)
    {
        Assert.Equal(expected, new OpenNettyParameter(value).IsEmpty);
    }

    [Fact]
    public void IsEmpty_DefaultParameter_ReturnsTrue()
    {
        Assert.True(default(OpenNettyParameter).IsEmpty);
    }

    [Fact]
    public void Empty_HasEmptyValue()
    {
        Assert.Equal(string.Empty, OpenNettyParameter.Empty.Value);
        Assert.True(OpenNettyParameter.Empty.IsEmpty);
    }

    [Fact]
    public void Parse_EmptyBuffer_ReturnsEmptyParameter()
    {
        var parameter = OpenNettyParameter.Parse(ReadOnlyMemory<byte>.Empty);

        Assert.Equal(OpenNettyParameter.Empty, parameter);
    }

    [Fact]
    public void Parse_ReadOnlyMemorySlice_ParsesOnlyTheSlice()
    {
        var buffer = new ReadOnlyMemory<byte>(Encoding.ASCII.GetBytes("a0012b"), 1, 4);

        Assert.Equal("0012", OpenNettyParameter.Parse(buffer).Value);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("12")]
    [InlineData("007")]
    public void Parse_AsciiDigits_ReturnsParameterWithMatchingValue(string value)
    {
        var parameter = OpenNettyParameter.Parse(Encoding.ASCII.GetBytes(value));

        Assert.Equal(value, parameter.Value);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("1*")]
    [InlineData("1#")]
    public void Parse_InvalidCharacters_ThrowsArgumentException(string value)
    {
        var buffer = Encoding.ASCII.GetBytes(value);

        Assert.Throws<ArgumentException>("value", () => OpenNettyParameter.Parse(buffer));
    }

    [Fact]
    public void Parse_NonAsciiBytes_ThrowsArgumentException()
    {
        var buffer = new byte[] { 0xFF };

        Assert.Throws<ArgumentException>("value", () => OpenNettyParameter.Parse(buffer));
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("00123")]
    public void Parse_String_ReturnsExpectedParameter(string value)
    {
        Assert.Equal(value, OpenNettyParameter.Parse(value).Value);
    }

    [Fact]
    public void Parse_NullString_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>("value", () => OpenNettyParameter.Parse((string) null!));
    }

    [Theory]
    [InlineData("a")]
    [InlineData("1#2")]
    [InlineData("\u0661")]
    [InlineData("\ud83d\ude00")]
    public void Parse_InvalidString_ThrowsArgumentException(string value)
    {
        Assert.Throws<ArgumentException>("value", () => OpenNettyParameter.Parse(value));
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    public void Parse_SingleSegmentSequence_ReturnsExpectedParameter(string value)
    {
        var buffer = new ReadOnlySequence<byte>(Encoding.ASCII.GetBytes(value));

        Assert.Equal(value, OpenNettyParameter.Parse(in buffer).Value);
    }

    [Fact]
    public void Parse_MultiSegmentSequence_ReturnsWholeParameter()
    {
        var buffer = CreateSequence("00", "", "123");

        Assert.Equal("00123", OpenNettyParameter.Parse(in buffer).Value);
    }

    [Fact]
    public void Parse_MultiSegmentSequenceSlice_ParsesOnlyTheSlice()
    {
        var buffer = CreateSequence("a00", "", "12b").Slice(1, 4);

        Assert.Equal("0012", OpenNettyParameter.Parse(in buffer).Value);
    }

    [Fact]
    public void Parse_EmptyMultiSegmentSequence_ReturnsEmptyParameter()
    {
        var buffer = CreateSequence("", "");

        Assert.Equal(OpenNettyParameter.Empty, OpenNettyParameter.Parse(in buffer));
    }

    [Theory]
    [InlineData("1", "a")]
    [InlineData("1", "#")]
    [InlineData("1", "\u00ff")]
    public void Parse_InvalidMultiSegmentSequence_ThrowsArgumentException(string first, string second)
    {
        var buffer = CreateSequence(first, second);

        Assert.Throws<ArgumentException>("value", () => OpenNettyParameter.Parse(in buffer));
    }

    [Fact]
    public void Parse_NonAsciiByteInMultiSegmentSequence_ThrowsArgumentException()
    {
        var first = new MemorySegment(new byte[] { (byte) '1' });
        var last = first.Append(new byte[] { 0xFF });
        var buffer = new ReadOnlySequence<byte>(first, 0, last, last.Memory.Length);

        Assert.Throws<ArgumentException>("value", () => OpenNettyParameter.Parse(in buffer));
    }

    [Fact]
    public void ImplicitConversion_FromString_CreatesParameter()
    {
        OpenNettyParameter parameter = "42";

        Assert.Equal("42", parameter.Value);
    }

    [Fact]
    public void ImplicitConversion_FromInvalidString_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>("value", () => (OpenNettyParameter) "x");
    }

    [Theory]
    [InlineData("1", "1", true)]
    [InlineData("1", "2", false)]
    [InlineData("", "", true)]
    [InlineData("01", "1", false)]
    public void Equals_ComparesValues(string left, string right, bool expected)
    {
        var first = new OpenNettyParameter(left);
        var second = new OpenNettyParameter(right);

        Assert.Equal(expected, first.Equals(second));
        Assert.Equal(expected, first.Equals((object) second));
        Assert.Equal(expected, first == second);
        Assert.Equal(!expected, first != second);
    }

    [Fact]
    public void Equals_DefaultParameters_ReturnsTrue()
    {
        Assert.True(default(OpenNettyParameter) == default);
    }

    [Fact]
    public void Equals_DefaultAndEmptyParameters_ReturnsFalse()
    {
        Assert.NotEqual(default, OpenNettyParameter.Empty);
    }

    [Fact]
    public void Equals_Null_ReturnsFalse()
    {
        Assert.False(new OpenNettyParameter("1").Equals((object?) null));
    }

    [Fact]
    public void Equals_ObjectOfAnotherType_ReturnsFalse()
    {
        Assert.False(new OpenNettyParameter("1").Equals((object) "1"));
    }

    [Fact]
    public void GetHashCode_EqualParameters_ReturnsSameHashCode()
    {
        Assert.Equal(new OpenNettyParameter("12").GetHashCode(), new OpenNettyParameter("12").GetHashCode());
    }

    [Fact]
    public void GetHashCode_DifferentParameters_ReturnsDifferentHashCodes()
    {
        Assert.NotEqual(new OpenNettyParameter("12").GetHashCode(), new OpenNettyParameter("21").GetHashCode());
    }

    [Fact]
    public void GetHashCode_DefaultParameter_ReturnsZero()
    {
        Assert.Equal(0, default(OpenNettyParameter).GetHashCode());
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("0042")]
    public void ToString_ReturnsValue(string value)
    {
        Assert.Equal(value, new OpenNettyParameter(value).ToString());
    }

    [Fact]
    public void ToString_DefaultParameter_ReturnsEmptyString()
    {
        Assert.Equal(string.Empty, default(OpenNettyParameter).ToString());
    }

    private static ReadOnlySequence<byte> CreateSequence(params string[] segments)
    {
        MemorySegment? first = null;
        MemorySegment? last = null;

        foreach (var segment in segments)
        {
            last = last is null ? first = new(Encoding.ASCII.GetBytes(segment)) : last.Append(Encoding.ASCII.GetBytes(segment));
        }

        return new ReadOnlySequence<byte>(first!, 0, last!, last!.Memory.Length);
    }

    private sealed class MemorySegment : ReadOnlySequenceSegment<byte>
    {
        public MemorySegment(ReadOnlyMemory<byte> memory) => Memory = memory;

        public MemorySegment Append(ReadOnlyMemory<byte> memory)
        {
            var next = new MemorySegment(memory) { RunningIndex = RunningIndex + Memory.Length };
            Next = next;

            return next;
        }
    }
}
