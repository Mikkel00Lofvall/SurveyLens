using Microsoft.Extensions.Logging;
using SurveyLens.Services;

namespace SurveyLens;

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
			});

		builder.Services.AddMauiBlazorWebView();
		builder.Services.AddSingleton<FileService>();
		builder.Services.AddSingleton<StorageService>();
		builder.Services.AddSingleton<ExcelReaderService>();
		builder.Services.AddSingleton<ExcelWriterService>();
		builder.Services.AddSingleton<ChartDataService>();
		builder.Services.AddSingleton<FinalDataBuilder>();
		builder.Services.AddSingleton<SettingsService>();
		builder.Services.AddSingleton<CleaningLogService>();
		builder.Services.AddSingleton<AnalysisService>();
		builder.Services.AddSingleton<ChartExportService>();

#if DEBUG
		builder.Services.AddBlazorWebViewDeveloperTools();
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
