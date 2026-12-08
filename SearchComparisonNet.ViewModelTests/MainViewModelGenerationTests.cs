namespace SearchComparisonNet.ViewModelTests;

public class MainViewModelGenerationTests
{
    [Fact]
    public Task Dataset_creation_runs_off_dispatcher_and_can_be_cancelled() =>
        WpfSynchronizationContextFixture.RunAsync(async () =>
        {
            var dispatcherThread = Environment.CurrentManagedThreadId;
            var started = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            var factory = new ControlledFactory(token =>
            {
                started.TrySetResult(Environment.CurrentManagedThreadId);
                if (!token.WaitHandle.WaitOne(TimeSpan.FromSeconds(5)))
                    throw new TimeoutException("The test did not cancel dataset creation.");
                token.ThrowIfCancellationRequested();
                throw new InvalidOperationException("Cancellation was not requested.");
            });
            var sut = new MainViewModel(factory);
            List<int> notifications = [];
            sut.PropertyChanged += (_, _) => notifications.Add(Environment.CurrentManagedThreadId);
            var run = sut.SimulateCommand.ExecuteAsync(null);
            try
            {
                var workerThread = await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
                Assert.NotEqual(dispatcherThread, workerThread);
                Assert.True(sut.IsSimulating);
                Assert.True(sut.CancelCommand.CanExecute(null));
                Assert.False(sut.SimulateCommand.CanExecute(null));
                Assert.Equal(Visibility.Visible, sut.ProgressBarVisibility);

                sut.CancelCommand.Execute(null);
                await run.WaitAsync(TimeSpan.FromSeconds(5));

                Assert.False(sut.IsSimulating);
                Assert.False(sut.IsSearchEnabled);
                Assert.Equal(string.Empty, sut.DataSample);
                Assert.Equal(Visibility.Hidden, sut.ProgressBarVisibility);
                Assert.True(sut.SimulateCommand.CanExecute(null));
                Assert.False(sut.CancelCommand.CanExecute(null));
                Assert.All(notifications, thread => Assert.Equal(dispatcherThread, thread));
            }
            finally
            {
                sut.SimulateCommand.Cancel();
            }
        });

    [Fact]
    public Task Cancellation_after_factory_return_does_not_publish_stale_data() =>
        WpfSynchronizationContextFixture.RunAsync(async () =>
        {
            var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var release = new ManualResetEventSlim();
            var comparison = new FakeSearchComparison(new FakeSearch(), new FakeSearch { NoOfEntries = 10 });
            var factory = new ControlledFactory(_ =>
            {
                started.TrySetResult();
                if (!release.Wait(TimeSpan.FromSeconds(5), CancellationToken.None))
                    throw new TimeoutException("The test did not release dataset creation.");
                return comparison;
            });
            var sut = new MainViewModel(factory)
            {
                LinearAvgNoOfIterations = 12,
                LinearAvgElapsedTime = 34,
                BinaryAvgNoOfIterations = 56,
                BinaryAvgElapsedTime = 78
            };
            var run = sut.SimulateCommand.ExecuteAsync(null);
            try
            {
                await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
                AssertSimulationResultsAreReset(sut);
                sut.CancelCommand.Execute(null);
                release.Set();
                await run.WaitAsync(TimeSpan.FromSeconds(5));

                Assert.Equal(string.Empty, sut.DataSample);
                AssertSimulationResultsAreReset(sut);
                Assert.False(sut.IsSearchEnabled);
                Assert.False(sut.IsSimulating);
                Assert.Equal(Visibility.Hidden, sut.ProgressBarVisibility);
            }
            finally
            {
                release.Set();
                sut.SimulateCommand.Cancel();
            }
        });

    private static void AssertSimulationResultsAreReset(MainViewModel viewModel) =>
        Assert.Multiple(
            () => Assert.Equal(0, viewModel.LinearAvgNoOfIterations),
            () => Assert.Equal(0, viewModel.LinearAvgElapsedTime),
            () => Assert.Equal(0, viewModel.BinaryAvgNoOfIterations),
            () => Assert.Equal(0, viewModel.BinaryAvgElapsedTime));

    [Fact]
    public Task Factory_failure_propagates_and_resets_ui_state() =>
        WpfSynchronizationContextFixture.RunAsync(async () =>
        {
            var sut = new MainViewModel(new ControlledFactory(_ => throw new InvalidOperationException("Generation failed")));

            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.SimulateCommand.ExecuteAsync(null));

            Assert.Equal("Generation failed", error.Message);
            Assert.False(sut.IsSimulating);
            Assert.False(sut.IsSearchEnabled);
            Assert.Equal(Visibility.Hidden, sut.ProgressBarVisibility);
            Assert.True(sut.SimulateCommand.CanExecute(null));
            Assert.False(sut.CancelCommand.CanExecute(null));
        });

    [Fact]
    public async Task Search_failure_clears_incomplete_data_and_previous_aggregates()
    {
        var linear = new FakeSearch(noOfIterations: 2);
        var binary = new FakeSearch(noOfIterations: 3) { NoOfEntries = 10 };
        var sut = new MainViewModel(new ControlledFactory(_ => new FakeSearchComparison(linear, binary)))
        {
            NoOfSearchesText = "1000"
        };

        await sut.SimulateCommand.ExecuteAsync(null);

        linear.OnFindItem = () => throw new InvalidOperationException("Search failed");
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.SimulateCommand.ExecuteAsync(null));

        Assert.Multiple(
            () => Assert.Equal("Search failed", error.Message),
            () => AssertSimulationResultsAreReset(sut),
            () => Assert.Equal(string.Empty, sut.DataSample),
            () => Assert.False(sut.IsSearchEnabled),
            () => Assert.False(sut.IsSimulating));
    }

    private sealed class ControlledFactory(Func<CancellationToken, ISearchComparison> create) : ISearchComparisonFactory
    {
        public ISearchComparison Create(int noOfEntries, CancellationToken token = default) => create(token);
    }
}
