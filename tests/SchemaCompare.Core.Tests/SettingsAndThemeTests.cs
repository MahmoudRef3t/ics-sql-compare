using System;
using System.IO;
using SchemaCompare.Desktop.Settings;
using Xunit;

namespace SchemaCompare.Core.Tests
{
    public class SettingsAndThemeTests
    {
        private static string TempSettingsPath()
        {
            string folder = Path.Combine(Path.GetTempPath(), "schemacompare-tests", Guid.NewGuid().ToString("N"));
            return Path.Combine(folder, "settings.ini");
        }

        [Fact]
        public void Settings_RoundTripKeepsThemeConnectionsAndWindowSize()
        {
            string path = TempSettingsPath();
            var store = new SettingsFileStore(path);
            var settings = new AppSettings
            {
                Theme = AppTheme.Light,
                SourceConnectionString = "Data Source=SRV-SQL01;Initial Catalog=CityLand_Prod;Integrated Security=True",
                TargetConnectionString = "Data Source=SRV-SQL01;Initial Catalog=CityLand_Test;User ID=sa;Password=secret",
                WindowWidth = 1500,
                WindowHeight = 900,
                WindowMaximized = true
            };

            store.Save(settings);
            AppSettings loaded = new SettingsFileStore(path).Load();

            Assert.Equal(AppTheme.Light, loaded.Theme);
            Assert.Equal(settings.SourceConnectionString, loaded.SourceConnectionString);
            Assert.Equal(settings.TargetConnectionString, loaded.TargetConnectionString);
            Assert.Equal(1500, loaded.WindowWidth);
            Assert.Equal(900, loaded.WindowHeight);
            Assert.True(loaded.WindowMaximized);
        }

        [Fact]
        public void Settings_MissingFileGivesDefaultsWithDarkTheme()
        {
            AppSettings loaded = new SettingsFileStore(TempSettingsPath()).Load();

            Assert.Equal(AppTheme.Dark, loaded.Theme);
            Assert.Null(loaded.SourceConnectionString);
        }

        [Fact]
        public void Settings_CorruptFileFallsBackToDefaults()
        {
            string path = TempSettingsPath();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "this is not a settings file\n\u0000binary junk");

            AppSettings loaded = new SettingsFileStore(path).Load();

            Assert.Equal(AppTheme.Dark, loaded.Theme);
        }

        [Fact]
        public void ThemeService_ToggleIsPersistedForTheNextLaunch()
        {
            var store = new InMemorySettingsStore();
            var settings = new SettingsService(store);
            var themes = new ThemeService(settings);

            Assert.Equal(AppTheme.Dark, themes.Current);
            themes.Toggle();

            Assert.Equal(AppTheme.Light, themes.Current);

            // A fresh service over the same store is what the next launch does.
            var reopened = new SettingsService(store);
            Assert.Equal(AppTheme.Light, reopened.Current.Theme);
        }

        [Fact]
        public void ThemeService_RaisesChangeOnlyWhenTheThemeActuallyChanges()
        {
            var settings = new SettingsService(new InMemorySettingsStore());
            var themes = new ThemeService(settings);
            int raised = 0;
            themes.ThemeChanged += delegate { raised++; };

            themes.Set(AppTheme.Dark);
            themes.Toggle();
            themes.Toggle();

            Assert.Equal(2, raised);
        }

        [Fact]
        public void ConnectionString_IsPersistedWithoutThePassword()
        {
            var connection = new Desktop.ViewModels.ConnectionViewModel
            {
                Server = "SRV-SQL01",
                Database = "CityLand_Prod",
                IntegratedSecurity = false,
                UserName = "sa",
                Password = "secret"
            };

            Assert.Contains("Password=secret", connection.BuildConnectionString());
            Assert.DoesNotContain("secret", connection.BuildPersistedConnectionString());
        }
    }
}
