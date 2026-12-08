namespace SearchComparisonNet.GUI.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly ISearchComparisonFactory _searchComparisonFactory;
    private long _simulationRunId;

    // Minimum wall-clock interval between progress reports. Report(...) marshals to the UI thread,
    // so this bounds progress-bar updates to ~5 per second regardless of NoOfSearches.
    private const int ProgressReportIntervalMs = ProgressReportPolicy.DefaultIntervalMs;

    public MainViewModel(ISearchComparisonFactory searchComparisonFactory)
    {
        _searchComparisonFactory = searchComparisonFactory;

        InputValidation = new InputValidation() { ClassLevelCascadeMode = CascadeMode.Stop };
        NoOfEntriesText = ProblemConstants.InitialNoOfEntries.ToString(CultureInfo.InvariantCulture);
        NoOfSearchesText = ProblemConstants.InitialNoOfSearches.ToString(CultureInfo.InvariantCulture);

        IsSimulating = false;
        IsSearchEnabled = false;
        ProgressBarVisibility = Visibility.Hidden;
    }

    /************************************ Public Attributes ************************************/
    public InputValidation InputValidation { get; }

    public string ProgressBarLabel { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsSearchEnabled { get; set; }

    [ObservableProperty]
    public partial Visibility ProgressBarVisibility { get; set; }

    [ObservableProperty]
    public partial int NoOfEntries { get; set; }

    [ObservableProperty]
    public partial int NoOfSearches { get; set; }

    [ObservableProperty]
    public partial int? TargetIndex { get; set; }

    [ObservableProperty]
    public partial double BinaryAvgNoOfIterations { get; set; }

    [ObservableProperty]
    public partial double BinaryAvgElapsedTime { get; set; }

    [ObservableProperty]
    public partial double LinearAvgNoOfIterations { get; set; }

    [ObservableProperty]
    public partial double LinearAvgElapsedTime { get; set; }

    [ObservableProperty]
    public partial bool IsSimulating { get; set; }

    [ObservableProperty]
    public partial double ProgressBarValue { get; set; }

    [ObservableProperty]
    public partial string NoOfEntriesText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NoOfSearchesText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int? TargetValue { get; set; }

    // True when the most recent search resolved but the value was absent from the dataset.
    // Drives the "-1" convention and the "Not Found" tooltip on the Target Index box.
    [ObservableProperty]
    public partial bool TargetIndexNotFound { get; set; }

    // Tooltip for the Target Index box: explains the "-1" shown for a not-found value. Returns null
    // when there is nothing to show so WPF suppresses the tooltip popup entirely.
    public string? TargetIndexTooltip => TargetIndexNotFound ? "Not Found" : null;

    partial void OnTargetIndexNotFoundChanged(bool value) => OnPropertyChanged(nameof(TargetIndexTooltip));

    // A compact preview of the generated (sorted) dataset: first, middle, and last values,
    // separated by dots. Populated once a simulation has produced the data.
    [ObservableProperty]
    public partial string DataSample { get; set; } = string.Empty;

    partial void OnIsSimulatingChanged(bool value) => UpdateButtonFunctionality();

    partial void OnIsSearchEnabledChanged(bool value) => SearchCommand.NotifyCanExecuteChanged();

    partial void OnProgressBarValueChanged(double value)
    {
        ProgressBarLabel = Math.Round(value, 0) + "%";
        OnPropertyChanged(nameof(ProgressBarLabel));
    }

    partial void OnNoOfEntriesTextChanged(string value) =>
        ValidateAndParse(value, nameof(NoOfEntriesText), parsed => NoOfEntries = parsed,
            valid => IsNoOfEntriesValid = valid);

    partial void OnNoOfSearchesTextChanged(string value) =>
        ValidateAndParse(value, nameof(NoOfSearchesText), parsed => NoOfSearches = parsed,
            valid => IsNoOfSearchesValid = valid);

    private void ValidateAndParse(string value, string propertyName, Action<int> setParsedValue, Action<bool> setValid)
    {
        var result = InputValidation.Validate(this, context => context.IncludeProperties(propertyName));
        if (result.IsValid)
            setParsedValue(int.Parse(value, CultureInfo.CurrentCulture));

        setValid(result.IsValid);
        SetErrors(propertyName, result.Errors.Select(error => error.ErrorMessage));
        OnPropertyChanged(nameof(IsInputValid));
        UpdateButtonFunctionality();
    }

    // The lookup is no longer implicit: it runs on demand via SearchCommand (button or Enter).
    // Changing the value only refreshes the command's enabled state and clears any stale
    // "not found" feedback from a previous search.
    partial void OnTargetValueChanged(int? value)
    {
        TargetIndexNotFound = false;
        SearchCommand.NotifyCanExecuteChanged();
    }

    private void UpdateButtonFunctionality()
    {
        SimulateCommand.NotifyCanExecuteChanged();
        CancelCommand.NotifyCanExecuteChanged();
        SearchCommand.NotifyCanExecuteChanged();
    }

    /***************************************** Private Methods *****************************************/
    private bool CanSimulate() => !IsSimulating && IsInputValid;

    private bool CanCancel() => IsSimulating;

    // The generated SimulateCommand is an IAsyncRelayCommand; Cancel forwards to its Cancel()
    // because this toolkit version exposes cancellation as a method, not a separate command.
    [RelayCommand(CanExecute = nameof(CanCancel))]
    private void Cancel() => SimulateCommand.Cancel();

    // Search is available only for a valid target and after a completed dataset is ready.
    private bool CanSearch() => TargetValue is not null && IsSearchEnabled && !IsSimulating && BinarySearch is not null;

    // Runs a single binary-search lookup for the current Target Value. A value that is absent from
    // the completed dataset yields TargetIndex = -1 and a "Not found" tooltip.
    [RelayCommand(CanExecute = nameof(CanSearch))]
    private void Search()
    {
        if (BinarySearch is null || TargetValue is null)
        { return; }

        var searchItem = BinarySearch.FindItem(TargetValue.Value);
        if (searchItem.TargetIndex is null)
        {
            TargetIndexNotFound = true;
            TargetIndex = -1;
        }
        else
        {
            TargetIndexNotFound = false;
            TargetIndex = searchItem.TargetIndex;
        }
    }

    // Formats a preview of the sorted dataset as three groups joined by ", ..., ": the first N values,
    // N values around the middle, and the last N values, where N is SimulationConstants.DataSampleValueCount
    // (default 3). Values within each group are comma-separated, and a comma surrounds each " ... "
    // separator. Uses the ISearch indexer, so it reads the shared data without exposing the underlying array.
    private static string BuildDataSample(ISearch search)
    {
        var count = search.NoOfEntries;
        var perGroup = SimulationConstants.DataSampleValueCount;
        if (count == 0 || perGroup <= 0)
        { return string.Empty; }

        // When the collection is too small to show three distinct groups, just list every value.
        if (count <= perGroup * 3)
        { return FormatRange(search, 0, count); }

        var firstGroup = FormatRange(search, 0, perGroup);
        var middleGroup = FormatRange(search, (count - perGroup) / 2, perGroup);
        var lastGroup = FormatRange(search, count - perGroup, perGroup);

        return string.Join(", ..., ", firstGroup, middleGroup, lastGroup);
    }

    // Joins `length` values starting at `start` as comma-separated numbers using the ISearch indexer.
    private static string FormatRange(ISearch search, int start, int length)
    {
        var values = new string[length];
        for (var i = 0; i < length; i++)
        { values[i] = search[start + i].ToString(CultureInfo.InvariantCulture); }

        return string.Join(", ", values);
    }

    [RelayCommand(CanExecute = nameof(CanSimulate))]
    private async Task SimulateAsync(CancellationToken token)
    {
        IsSearchEnabled = false;
        TargetValue = null;
        TargetIndex = null;
        TargetIndexNotFound = false;
        DataSample = string.Empty;
        LinearSearch = null;
        BinarySearch = null;
        LinearAvgNoOfIterations = 0;
        LinearAvgElapsedTime = 0;
        BinaryAvgNoOfIterations = 0;
        BinaryAvgElapsedTime = 0;
        var noOfEntries = NoOfEntries;
        var noOfSearches = NoOfSearches;
        var runId = ++_simulationRunId;

        IsSimulating = true;
        ProgressBarVisibility = Visibility.Visible;

        // Progress callbacks marshal back to the UI thread. Ignore callbacks queued by a finished run.
        var progress = new Progress<double>(value =>
        {
            if (runId == _simulationRunId && IsSimulating)
                ProgressBarValue = value;
        });
        try
        {
            var (searchComparison, queries) = await Task.Run(() =>
            {
                var comparison = _searchComparisonFactory.Create(noOfEntries, token);
                var values = new int[noOfSearches];
                var nextRandomNo = comparison.NextRandomNo;
                for (var i = 0; i < values.Length; i++)
                {
                    token.ThrowIfCancellationRequested();
                    values[i] = nextRandomNo();
                }
                return (comparison, values);
            }, token);
            token.ThrowIfCancellationRequested();
            LinearSearch = searchComparison.LinearSearch;
            BinarySearch = searchComparison.BinarySearch;
            DataSample = BuildDataSample(BinarySearch);

            var linearResults = await RunSimulationAsync(LinearSearch, queries, progress, token);
            var binaryResults = await RunSimulationAsync(BinarySearch, queries, progress, token);

            LinearAvgNoOfIterations = linearResults.TotalNoOfIterations / noOfSearches;
            LinearAvgElapsedTime = linearResults.AverageMilliseconds(noOfSearches);

            BinaryAvgNoOfIterations = binaryResults.TotalNoOfIterations / noOfSearches;
            BinaryAvgElapsedTime = binaryResults.AverageMilliseconds(noOfSearches);

            IsSearchEnabled = true;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Cancellation is a normal outcome, not an error; results were reset when the run started.
            IsSearchEnabled = false;
        }
        finally
        {
            if (!IsSearchEnabled)
            {
                LinearSearch = null;
                BinarySearch = null;
                DataSample = string.Empty;
            }

            // Always run on the UI thread (continuation after await), so resetting the
            // progress bar here is thread-safe and deterministic.
            ProgressBarValue = 0;
            ProgressBarVisibility = Visibility.Hidden;
            IsSimulating = false;
        }
    }

    private static Task<SimulationRunResult> RunSimulationAsync(ISearch search, IReadOnlyList<int> queries, IProgress<double> progress, CancellationToken token) =>
        Task.Run(() => SimulationRunner.Run(search, queries, progress, ProgressReportIntervalMs, token), token);

    private ISearch? LinearSearch { get; set; }

    private ISearch? BinarySearch { get; set; }

    [ObservableProperty]
    public partial bool IsNoOfEntriesValid { get; set; }

    [ObservableProperty]
    public partial bool IsNoOfSearchesValid { get; set; }

    private bool IsInputValid => IsNoOfEntriesValid && IsNoOfSearchesValid;
}
