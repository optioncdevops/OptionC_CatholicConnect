namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="AppEnvironment"/>: the environment name comes from the command line or the process environment,
    /// then from the "Environment" key of appsettings.json, then defaults to Production.
    /// The tests change process-wide state, so they run in a collection that is never parallel and restore the state afterwards.
    /// </summary>
    [Collection(ProcessStateDefinition.Name)]
    public sealed class AppEnvironmentTests: IDisposable
    {
        private readonly string _folder = Path.Combine(Path.GetTempPath(), "sdbwg-env-" + Guid.NewGuid().ToString("N"));
        private readonly string _originalDirectory = Directory.GetCurrentDirectory();
        private readonly string? _originalAspNetEnvironment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        private readonly string? _originalDotNetEnvironment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");

        public AppEnvironmentTests()
        {
            _ = Directory.CreateDirectory(_folder);
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", null);
            Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", null);
            Directory.SetCurrentDirectory(_folder);
        }

        public void Dispose()
        {
            Directory.SetCurrentDirectory(_originalDirectory);
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", _originalAspNetEnvironment);
            Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", _originalDotNetEnvironment);
            Directory.Delete(_folder, true);
        }

        [Fact]
        public void CreateBuilder_NullArguments_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => AppEnvironment.CreateBuilder(null!));
        }

        [Fact]
        public void CreateBuilder_NoAppSettingsAndNoOverride_UsesProduction()
        {
            Assert.Equal("Production", AppEnvironment.CreateBuilder([]).Environment.EnvironmentName);
        }

        [Fact]
        public void CreateBuilder_EnvironmentKeyInAppSettings_UsesIt()
        {
            WriteAppSettings(/*lang=json,strict*/ "{ \"Environment\": \"Pilot\" }");

            Assert.Equal("Pilot", AppEnvironment.CreateBuilder([]).Environment.EnvironmentName);
        }

        [Fact]
        public void CreateBuilder_AppSettingsWithCommentsAndTrailingCommas_StillReadsTheKey()
        {
            WriteAppSettings(/*lang=json*/ "{\r\n  // the environment of this machine\r\n  \"Environment\": \" Staging \",\r\n}");

            Assert.Equal("Staging", AppEnvironment.CreateBuilder([]).Environment.EnvironmentName);
        }

        [Fact]
        public void CreateBuilder_AppSettingsOfTheChosenEnvironment_IsLoaded()
        {
            WriteAppSettings(/*lang=json,strict*/ "{ \"Environment\": \"Pilot\" }");
            File.WriteAllText(Path.Combine(_folder, "appsettings.Pilot.json"), /*lang=json,strict*/ "{ \"Marker\": \"from-pilot\" }");

            var builder = AppEnvironment.CreateBuilder([]);

            Assert.Equal("from-pilot", builder.Configuration["Marker"]);
        }

        [Theory]
        [InlineData(/*lang=json,strict*/ "{ \"Environment\": \"\" }")]
        [InlineData(/*lang=json,strict*/ "{ \"Environment\": \"   \" }")]
        [InlineData(/*lang=json,strict*/ "{ \"Environment\": 5 }")]
        [InlineData(/*lang=json,strict*/ "{ \"Other\": \"Pilot\" }")]
        public void CreateBuilder_AppSettingsWithoutUsableEnvironment_UsesProduction(string appSettings)
        {
            WriteAppSettings(appSettings);

            Assert.Equal("Production", AppEnvironment.CreateBuilder([]).Environment.EnvironmentName);
        }

        [Fact]
        public void CreateBuilder_EnvironmentArgument_BeatsAppSettings()
        {
            WriteAppSettings(/*lang=json,strict*/ "{ \"Environment\": \"Pilot\" }");

            Assert.Equal("Live", AppEnvironment.CreateBuilder(["--environment=Live"]).Environment.EnvironmentName);
        }

        [Fact]
        public void CreateBuilder_EnvironmentArgumentInOtherCase_BeatsAppSettings()
        {
            WriteAppSettings(/*lang=json,strict*/ "{ \"Environment\": \"Pilot\" }");

            Assert.Equal("Live", AppEnvironment.CreateBuilder(["--ENVIRONMENT=Live"]).Environment.EnvironmentName);
        }

        [Fact]
        public void CreateBuilder_AspNetCoreEnvironmentVariable_BeatsAppSettings()
        {
            WriteAppSettings(/*lang=json,strict*/ "{ \"Environment\": \"Pilot\" }");
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Staging");

            Assert.Equal("Staging", AppEnvironment.CreateBuilder([]).Environment.EnvironmentName);
        }

        [Fact]
        public void CreateBuilder_DotNetEnvironmentVariable_BeatsAppSettings()
        {
            WriteAppSettings(/*lang=json,strict*/ "{ \"Environment\": \"Pilot\" }");
            Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", "Staging");

            Assert.Equal("Staging", AppEnvironment.CreateBuilder([]).Environment.EnvironmentName);
        }

        private void WriteAppSettings(string json)
        {
            File.WriteAllText(Path.Combine(_folder, "appsettings.json"), json);
        }
    }
}
