using ScheduleXmlCore.Models;
using ScheduleXmlCore.Services;
using ScheduleXmlCore.Strategies;

namespace ScheduleXmlApp;

public partial class MainPage : ContentPage
{
    private const string AnyValue = "(будь-яке)";
    private const string XslFileName = "Schedule.xsl";
    private const string SampleFileName = "Schedule.xml";

    private readonly ScheduleService _service = new();
    private readonly List<(FieldValues Field, Picker Picker)> _pickers = new();

    public MainPage()
    {
        InitializeComponent();
    }

    private async void OnOpenClicked(object? sender, EventArgs e)
    {
        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Виберіть XML-файл розкладу",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.WinUI, new[] { ".xml" } },
                    { DevicePlatform.MacCatalyst, new[] { "public.xml" } },
                    { DevicePlatform.Android, new[] { "text/xml", "application/xml" } },
                    { DevicePlatform.iOS, new[] { "public.xml" } },
                }),
            });
            if (file is not null) await OpenFileAsync(file.FullPath, file.FileName);
        }
        catch (Exception ex)
        {
            await ShowError($"Не вдалося відкрити файл: {ex.Message}");
        }
    }

    private async void OnOpenSampleClicked(object? sender, EventArgs e)
    {
        try
        {
            string path = Path.Combine(FileSystem.CacheDirectory, SampleFileName);
            await using (var source = await FileSystem.OpenAppPackageFileAsync(SampleFileName))
            await using (var target = File.Create(path))
                await source.CopyToAsync(target);

            await OpenFileAsync(path, SampleFileName + " (приклад)");
        }
        catch (Exception ex)
        {
            await ShowError($"Не вдалося відкрити приклад: {ex.Message}");
        }
    }

    private async Task OpenFileAsync(string path, string displayName)
    {
        try
        {
            _service.Open(path);
        }
        catch (InvalidDataException ex)
        {
            await ShowError(ex.Message);
            return;
        }

        FileLabel.Text = displayName;
        FileLabel.TextColor = Colors.Green;
        BuildFilters();
        ClearOutput();
        OutputEditor.Text = $"Файл завантажено. Полів для пошуку: {_service.Fields.Count}.\n" +
                            "Виберіть значення ліворуч і натисніть «Пошук».";
    }

    private void BuildFilters()
    {
        _pickers.Clear();
        FiltersGrid.Children.Clear();
        FiltersGrid.RowDefinitions.Clear();

        int row = 0;
        foreach (var field in _service.Fields)
        {
            FiltersGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var label = new Label
            {
                Text = field.DisplayName,
                VerticalOptions = LayoutOptions.Center,
            };
            var picker = new Picker { Title = field.DisplayName };
            var items = new List<string> { AnyValue };
            items.AddRange(field.Values);
            picker.ItemsSource = items;
            picker.SelectedIndex = 0;

            FiltersGrid.Add(label, 0, row);
            FiltersGrid.Add(picker, 1, row);
            _pickers.Add((field, picker));
            row++;
        }
    }

    private async void OnSearchClicked(object? sender, EventArgs e)
    {
        if (!_service.IsLoaded)
        {
            await ShowError("Спочатку відкрийте XML-файл");
            return;
        }

        try
        {
            var results = _service.Search(SelectedMethod(), BuildCriteria());
            ResultsHeader.Text = $"Знайдено: {results.Count}";
            QueryLabel.Text = _service.LastQuery;
            OutputEditor.Text = results.Count == 0
                ? "Нічого не знайдено"
                : string.Join("\n\n────────────\n\n", results.Select(l => l.ToString()));
        }
        catch (Exception ex)
        {
            await ShowError($"Помилка під час пошуку: {ex.Message}");
        }
    }

    private SearchMethod SelectedMethod() =>
        SaxRadio.IsChecked ? SearchMethod.Sax :
        DomRadio.IsChecked ? SearchMethod.Dom :
        SearchMethod.Linq;

    private SearchCriteria BuildCriteria()
    {
        var criteria = new SearchCriteria { Keyword = KeywordEntry.Text ?? "" };
        foreach (var (field, picker) in _pickers)
        {
            if (picker.SelectedItem is string value && value != AnyValue)
                criteria.Filters.Add(new SearchFilter(field.Name, field.IsAttribute, value));
        }
        return criteria;
    }

    private void OnClearClicked(object? sender, EventArgs e)
    {
        foreach (var (_, picker) in _pickers) picker.SelectedIndex = 0;
        KeywordEntry.Text = "";
        _service.ClearResults();
        ClearOutput();
    }

    private void ClearOutput()
    {
        ResultsHeader.Text = "Результати";
        QueryLabel.Text = "";
        OutputEditor.Text = "";
    }

    private async void OnHtmlClicked(object? sender, EventArgs e)
    {
        if (!_service.IsLoaded)
        {
            await ShowError("Спочатку відкрийте XML-файл");
            return;
        }

        try
        {
            string xsl;
            await using (var xslStream = await FileSystem.OpenAppPackageFileAsync(XslFileName))
            using (var reader = new StreamReader(xslStream))
                xsl = await reader.ReadToEndAsync();

            string? path = await PickHtmlPathAsync();
            if (path is null) return;

            await using (var output = File.Create(path))
                _service.SaveHtml(xsl, output);

            string what = _service.LastResults is null ? "увесь файл" : "результати пошуку";
            if (await DisplayAlert("HTML збережено", $"Збережено {what}:\n{path}\n\nВідкрити у браузері?", "Так", "Ні"))
                await Launcher.Default.OpenAsync(new OpenFileRequest("Розклад", new ReadOnlyFile(path)));
        }
        catch (Exception ex)
        {
            await ShowError($"Не вдалося створити HTML: {ex.Message}");
        }
    }

    private static async Task<string?> PickHtmlPathAsync()
    {
#if WINDOWS
        var picker = new Windows.Storage.Pickers.FileSavePicker
        {
            SuggestedFileName = "розклад",
            SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.DocumentsLibrary,
        };
        picker.FileTypeChoices.Add("HTML-сторінка", new List<string> { ".html" });

        var window = Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView as MauiWinUIWindow;
        if (window is null) return null;
        WinRT.Interop.InitializeWithWindow.Initialize(picker, window.WindowHandle);

        var file = await picker.PickSaveFileAsync();
        return file?.Path;
#else
        await Task.CompletedTask;
        return Path.Combine(FileSystem.AppDataDirectory, "розклад.html");
#endif
    }

    private async void OnHelpClicked(object? sender, EventArgs e) =>
        await DisplayAlert("Довідка",
            "Лабораторна робота №2 «Робота з файлами XML», тема «Розклад».\n" +
            "Автор: Бразняк Євгеній, група К-18.\n\n" +
            "1. «Відкрити XML» або «Відкрити приклад» — завантажити розклад.\n" +
            "2. Ліворуч у списках з'являться значення, які є у файлі. Виберіть потрібні " +
            "(«(будь-яке)» — без обмеження) та/або введіть ключове слово.\n" +
            "3. Виберіть спосіб аналізу: SAX, DOM або LINQ to XML, натисніть «Пошук». " +
            "Над результатами показано згенерований запит.\n" +
            "4. «Clear» — очистити результати й параметри пошуку.\n" +
            "5. «Зберегти HTML» — XSL-трансформація: результати пошуку або, якщо пошуку не було, весь файл.\n\n" +
            "Шаблони: Стратегія (SAX/DOM/LINQ), Фабрика (створення стратегії), Фасад (ScheduleService).",
            "OK");

    private async void OnExitClicked(object? sender, EventArgs e)
    {
        if (await DisplayAlert("Вихід", "Чи дійсно ви хочете завершити роботу з програмою?", "Так", "Ні"))
            Application.Current?.Quit();
    }

    private Task ShowError(string message) => DisplayAlert("Помилка", message, "OK");
}
