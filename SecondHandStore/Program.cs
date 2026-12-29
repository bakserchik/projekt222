using System.Globalization;
using SecondHandStore.Data;
using SecondHandStore.UI;

namespace SecondHandStore;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pl-PL");
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture;
        ApplicationConfiguration.Initialize();
        try
        {
            string legacyPath = Path.Combine(AppContext.BaseDirectory, "secondhand.db");
            string folder = Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData), "SecondHandStore");
            Directory.CreateDirectory(folder);
            string path = File.Exists(legacyPath) ? legacyPath : Path.Combine(folder, "secondhand.db");
            var database = new Database(path);
            database.Initialize();
            Application.Run(new MainForm(database));
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "SecondHandStore — błąd", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
