using TrainingLog.Forms;
using TrainingLog.Readers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TrainingLog.Data;
using TrainingLog.Services;

namespace TrainingLog;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("ru-RU");
        try
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrainingLogVariant7");
            Directory.CreateDirectory(folder);
            var connection = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
            {
                DataSource = Path.Combine(folder, "workouts.db")
            };
            var services = new ServiceCollection();
            services.AddDbContext<WorkoutContext>(o => o.UseSqlite(connection.ToString()));
            services.AddScoped(typeof(Service<>));
            services.AddSingleton<WorkoutReaderFactory>();
            services.AddScoped<WorkoutStore>();
            services.AddTransient<MainForm>();
            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            DatabaseSetup.Initialize(scope.ServiceProvider.GetRequiredService<WorkoutContext>());
            Application.Run(scope.ServiceProvider.GetRequiredService<MainForm>());
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.GetBaseException().Message, "Ошибка открытия приложения", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
