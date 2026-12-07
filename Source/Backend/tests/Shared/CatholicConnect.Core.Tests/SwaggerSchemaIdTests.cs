using System.Reflection.Emit;

namespace CatholicConnect.Core.Tests
{
    /// <summary>
    /// Tests for CommonServiceExtension.SchemaIdOf: the Swagger schema ids, so a shared EDCommon or DPCommon class and a service's own class of the same name
    /// can be in one Swagger document (the Parish Acutis CfrSyncRunDTO clash of 2026-12-07).
    /// </summary>
    public sealed class SwaggerSchemaIdTests
    {
        /// <summary>
        /// Builds an empty public class with the given full name at run time (a sample in a shared library's namespace, which this project's folders cannot hold).
        /// </summary>
        /// <param name="fullName">The namespace and the class name.</param>
        /// <returns>The built type.</returns>
        private static Type SampleType(string fullName)
        {
            var module = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("SchemaIdSamples"), AssemblyBuilderAccess.Run).DefineDynamicModule("SchemaIdSamples");
            return module.DefineType(fullName, TypeAttributes.Public | TypeAttributes.Class).CreateType();
        }

        /// <summary>A type outside the shared libraries keeps its class name.</summary>
        [Fact]
        public void SchemaIdOf_PlainType_IsClassName()
        {
            Assert.Equal("SwaggerSchemaIdTests", CommonServiceExtension.SchemaIdOf(typeof(SwaggerSchemaIdTests)));
        }

        /// <summary>A generic type is its arguments' ids followed by its name, as Swashbuckle names it by default.</summary>
        [Fact]
        public void SchemaIdOf_GenericType_IsArgumentsThenName()
        {
            Assert.Equal("StringList", CommonServiceExtension.SchemaIdOf(typeof(List<string>)));
        }

        /// <summary>A type of a shared library is prefixed with the library name, also inside a generic type.</summary>
        [Fact]
        public void SchemaIdOf_SharedLibraryType_IsPrefixed()
        {
            Assert.Equal("EDCommonCfrSyncRunDTO", CommonServiceExtension.SchemaIdOf(SampleType("CatholicConnect.EDCommon.Infrastructure.Models.Input.CfrSync.CfrSyncRunDTO")));
            Assert.Equal("DPCommonSampleList", CommonServiceExtension.SchemaIdOf(typeof(List<>).MakeGenericType(SampleType("CatholicConnect.DPCommon.Samples.Sample"))));
        }

        /// <summary>A null type is refused.</summary>
        [Fact]
        public void SchemaIdOf_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => CommonServiceExtension.SchemaIdOf(null!));
        }
    }
}
