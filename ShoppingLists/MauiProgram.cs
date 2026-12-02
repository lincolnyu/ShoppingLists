using Microsoft.Extensions.Logging;
using ShoppingLists.Core;
using ShoppingLists.ViewModels;

namespace ShoppingLists
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            var dataPath = Path.Combine(FileSystem.AppDataDirectory, "shoppinglist.json");
            builder.Services.AddSingleton<IDataStore>(new JsonFileStore(dataPath));
            builder.Services.AddSingleton<ShoppingListService>();
            builder.Services.AddSingleton<MainViewModel>();
            builder.Services.AddSingleton<MainPage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
