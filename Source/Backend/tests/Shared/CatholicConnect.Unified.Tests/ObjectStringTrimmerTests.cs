namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="ObjectStringTrimmer"/>: trims every writable public string property and nothing else.
    /// </summary>
    public class ObjectStringTrimmerTests
    {
        [Fact]
        public void TrimAllStrings_WritableStringProperties_AreTrimmed()
        {
            var item = new Person { FirstName = "  Ann ", LastName = "\tLee\r\n", Notes = "x" };

            ObjectStringTrimmer.TrimAllStrings(item);

            Assert.Equal("Ann", item.FirstName);
            Assert.Equal("Lee", item.LastName);
            Assert.Equal("x", item.Notes);
        }

        [Fact]
        public void TrimAllStrings_NullStringProperty_StaysNull()
        {
            var item = new Person { FirstName = null };

            ObjectStringTrimmer.TrimAllStrings(item);

            Assert.Null(item.FirstName);
        }

        [Fact]
        public void TrimAllStrings_NonStringAndReadOnlyProperties_AreLeftAlone()
        {
            var item = new Person { Age = 42 };

            ObjectStringTrimmer.TrimAllStrings(item);

            Assert.Equal(42, item.Age);
            Assert.Equal("  fixed  ", item.ReadOnlyText);
        }

        [Fact]
        public void TrimAllStrings_NullObject_DoesNothing()
        {
            ObjectStringTrimmer.TrimAllStrings(null);
        }

        [Fact]
        public void TrimAllStrings_SameTypeTwice_TrimsBothObjects()
        {
            var first = new Person { FirstName = " a " };
            var second = new Person { FirstName = " b " };

            ObjectStringTrimmer.TrimAllStrings(first);
            ObjectStringTrimmer.TrimAllStrings(second);

            Assert.Equal("a", first.FirstName);
            Assert.Equal("b", second.FirstName);
        }

        [Fact]
        public void TrimAllStrings_TypeWithoutStringProperties_DoesNothing()
        {
            var item = new Numbers { Value = 5 };

            ObjectStringTrimmer.TrimAllStrings(item);

            Assert.Equal(5, item.Value);
        }

        private sealed class Person
        {
            public string? FirstName { get; set; }

            public string? LastName { get; set; }

            public string Notes { get; set; } = string.Empty;

            public int Age { get; set; }

            public string ReadOnlyText { get; } = "  fixed  ";
        }

        private sealed class Numbers
        {
            public int Value { get; set; }
        }
    }
}
