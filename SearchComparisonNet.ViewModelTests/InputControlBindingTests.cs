namespace SearchComparisonNet.ViewModelTests;

public class InputControlBindingTests
{
    [Fact]
    public Task Editing_input_updates_the_view_model_and_shows_validation_errors() =>
        WpfSynchronizationContextFixture.RunAsync(async () =>
        {
            var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            try
            {
                application.Resources.MergedDictionaries.Add(new ResourceDictionary
                {
                    Source = new Uri("pack://application:,,,/SearchComparisonNet.GUI;component/Views/MyDictionary.xaml")
                });
                var sut = ViewModelFactory.Create();
                var control = new InputControl { DataContext = sut };
                var grid = Assert.IsType<Grid>(control.Content);
                var entries = grid.Children.OfType<TextBox>().Single(box =>
                    BindingOperations.GetMultiBinding(box, TextBox.TextProperty)?.Bindings[0] is Binding binding &&
                    binding.Path.Path == nameof(MainViewModel.NoOfEntriesText));
                var searches = grid.Children.OfType<TextBox>().Single(box =>
                    BindingOperations.GetMultiBinding(box, TextBox.TextProperty)?.Bindings[0] is Binding binding &&
                    binding.Path.Path == nameof(MainViewModel.NoOfSearchesText));
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Assert.Equal("500.00E+03", entries.Text);
                Assert.Equal("5.00E+03", searches.Text);

                entries.Text = "0";
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Assert.Equal("0", sut.NoOfEntriesText);
                Assert.False(sut.SimulateCommand.CanExecute(null));
                Assert.Equal(ProblemConstants.OutOfRangeNoOfEntriesMsg, Assert.Single(Validation.GetErrors(entries)).ErrorContent);

                entries.Text = "123456";
                searches.Text = "invalid";
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Assert.Equal(123456, sut.NoOfEntries);
                Assert.Equal("123.46E+03", entries.Text);
                Assert.False(Validation.GetHasError(entries));
                Assert.Equal(ProblemConstants.InvalidNoOfSearchesMsg, Assert.Single(Validation.GetErrors(searches)).ErrorContent);
                Assert.False(sut.SimulateCommand.CanExecute(null));

                searches.Text = ProblemConstants.MinNoOfSearches.ToString();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Assert.False(Validation.GetHasError(searches));
                Assert.True(sut.SimulateCommand.CanExecute(null));

                await AssertStatisticsControlBindingsAsync();
            }
            finally
            {
                application.Shutdown();
            }
        });

    private static async Task AssertStatisticsControlBindingsAsync()
    {
        var viewModel = ViewModelFactory.Create();
        viewModel.LinearAvgNoOfIterations = 12345.6;
        viewModel.LinearAvgElapsedTime = 12345.6;
        viewModel.BinaryAvgNoOfIterations = 12345.6;
        viewModel.BinaryAvgElapsedTime = 12345.6;
        var control = new StatisticsControl { DataContext = viewModel };
        var results = Assert.IsType<Grid>(control.Content).Children
            .OfType<SimulationResultControl>()
            .ToArray();

        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

        Assert.Collection(results,
            linear => AssertResult(linear, "Linear Simulation Results", "12.35E+03", "1.23E+04"),
            binary => AssertResult(binary, "Binary Simulation Results", "1.23E+04", "1.23E+04"));
    }

    private static void AssertResult(
        SimulationResultControl control, string title, string iterations, string elapsedTime)
    {
        Assert.Equal(title, control.Title);
        Assert.Equal(iterations, control.AvgIterations);
        Assert.Equal(elapsedTime, control.AvgElapsedTime);

        var contentGrid = Assert.IsType<Grid>(Assert.IsType<Border>(control.Content).Child);
        var iterationLabel = contentGrid.Children.OfType<Label>().Single(label =>
            Grid.GetRow(label) == 1 && Grid.GetColumn(label) == 1);
        var elapsedLabel = contentGrid.Children.OfType<Label>().Single(label =>
            Grid.GetRow(label) == 2 && Grid.GetColumn(label) == 1);

        Assert.Equal(iterations, iterationLabel.Content);
        Assert.Equal(elapsedTime, elapsedLabel.Content);
    }
}
