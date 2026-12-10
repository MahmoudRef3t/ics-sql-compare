using SchemaCompare.Desktop.Schema;
using SchemaCompare.Desktop.Settings;
using SchemaCompare.Desktop.ViewModels;

namespace SchemaCompare.Desktop
{
    /// <summary>
    /// The object the XAML designer and the first-run screen use. It runs the real comparison over
    /// the demo schemas, so what you see in Visual Studio is what the window does with real data.
    /// </summary>
    public static class DesignData
    {
        public static MainViewModel CreateMainViewModel()
        {
            var settings = new SettingsService(new InMemorySettingsStore());
            var viewModel = new MainViewModel(new SqlSchemaProvider(), settings, new ThemeService(settings));
            viewModel.LoadDemo();
            return viewModel;
        }
    }
}
