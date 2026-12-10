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
        public void Settings_MissingFileGivesDefaultsWithLightTheme()
        {
            AppSettings loaded = new SettingsFileStore(TempSettingsPath()).Load();

            Assert.Equal(AppTheme.Light, loaded.Theme);
            Assert.Null(loaded.SourceConnectionString);
        }

        [Fact]
        public void Settings_CorruptFileFallsBackToDefaults()
        {
            string path = TempSettingsPath();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "this is not a settings file\n\u0000binary junk");

            AppSettings loaded = new SettingsFileStore(path).Load();

            Assert.Equal(AppTheme.Light, loaded.Theme);
        }

        [Fact]
        public void ThemeService_ToggleIsPersistedForTheNextLaunch()
        {
            var store = new InMemorySettingsStore();
            var settings = new SettingsService(store);
            var themes = new ThemeService(settings);

            Assert.Equal(AppTheme.Light, themes.Current);
            themes.Toggle();

            Assert.Equal(AppTheme.Dark, themes.Current);

            // A fresh service over the same store is what the next launch does.
            var reopened = new SettingsService(store);
            Assert.Equal(AppTheme.Dark, reopened.Current.Theme);
        }

        [Fact]
        public void ThemeService_RaisesChangeOnlyWhenTheThemeActuallyChanges()
        {
            var settings = new SettingsService(new InMemorySettingsStore());
            var themes = new ThemeService(settings);
            int raised = 0;
            themes.ThemeChanged += delegate { raised++; };

            themes.Set(AppTheme.Light); // already light: no event
            themes.Set(AppTheme.Dark);  // 1
            themes.Toggle();            // 2
            themes.Toggle();            // 3

            Assert.Equal(3, raised);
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

        [Fact]
        public void Accent_IsPersistedAndDefaultsToSky()
        {
            string path = TempSettingsPath();
            var store = new SettingsFileStore(path);

            Assert.Equal(AccentPalette.DefaultHex, store.Load().AccentColor);

            var settings = new AppSettings { AccentColor = "#34D399" };
            store.Save(settings);

            Assert.Equal("#34D399", new SettingsFileStore(path).Load().AccentColor);
            Assert.Equal("#34D399", AccentPalette.Find(new SettingsFileStore(path).Load().AccentColor).Hex);

            // An unknown or hand-edited value falls back to the default instead of breaking the app.
            File.WriteAllText(path, "accent=#123456\n");
            Assert.Equal(AccentPalette.DefaultHex, new SettingsFileStore(path).Load().AccentColor);
        }

        [Fact]
        public void SavedPassword_ComesBackOutOfTheProfile()
        {
            string path = TempSettingsPath();
            var protector = new Desktop.Security.PlainSecretProtector();
            var connection = new Desktop.ViewModels.ConnectionViewModel
            {
                Server = "SRV-SQL01",
                Database = "CityLand_Prod",
                IntegratedSecurity = false,
                UserName = "sa",
                Password = "Str0ng!Passw0rd#2026",
                RememberPassword = true
            };

            var settings = new AppSettings();
            settings.RecentConnections.Add(connection.ToProfile(protector));
            new SettingsFileStore(path).Save(settings);

            AppSettings loaded = new SettingsFileStore(path).Load();
            Assert.Single(loaded.RecentConnections);
            Assert.Equal("sa", loaded.RecentConnections[0].UserName);
            Assert.Equal("Str0ng!Passw0rd#2026", loaded.RecentConnections[0].GetPassword(protector));
        }
    }
}
