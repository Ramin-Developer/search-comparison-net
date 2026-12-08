namespace SearchComparisonNet.Tests;

// Deterministic boundary/edge coverage for both search strategies over hand-crafted datasets
// (via FakeDataGenerator), independent of the random production DataGenerator. Running the same
// cases through both strategies also confirms they agree on these inputs.
public sealed class SearchEdgeCaseTests
{
    public static TheoryData<int[], int, int?, int, int> Cases => new()
    {
        { [], 5, null, 0, 1 },                    // empty dataset
        { [42], 42, 0, 1, 1 },                    // single element, found
        { [42], 7, null, 1, 2 },                  // single element, missing
        { [10, 20, 30, 40, 50], 10, 0, 1, 2 },    // first element
        { [10, 20, 30, 40, 50], 50, 4, 5, 3 },    // last element
        { [10, 20, 30, 40, 50], 30, 2, 3, 1 },    // middle element
        { [10, 20, 30, 40, 50], 25, null, 3, 4 }, // gap between entries
        { [10, 20, 30, 40, 50], 5, null, 1, 3 },  // below the smallest entry
        { [10, 20, 30, 40, 50], 99, null, 5, 4 }, // above the largest entry
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void Both_searches_return_expected_results(
        int[] data, int target, int? expectedIndex, int expectedLinearIterations, int expectedBinaryIterations)
    {
        var linear = new LinearSearch(new FakeDataGenerator(data)).FindItem(target);
        var binary = new BinarySearch(new FakeDataGenerator(data)).FindItem(target);

        Assert.Equal(expectedIndex, linear.TargetIndex);
        Assert.Equal(target, linear.TargetValue);
        Assert.Equal(expectedLinearIterations, linear.NoOfIterations);
        Assert.Equal(expectedIndex, binary.TargetIndex);
        Assert.Equal(target, binary.TargetValue);
        Assert.Equal(expectedBinaryIterations, binary.NoOfIterations);
    }
}
