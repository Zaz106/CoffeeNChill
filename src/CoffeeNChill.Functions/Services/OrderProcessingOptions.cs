namespace CoffeeNChill.Functions.Services;

public class OrderProcessingOptions
{
    // Visible simulation stages for the tracker/video; submission never waits for this delay.
    public TimeSpan StageDelay { get; } = TimeSpan.FromSeconds(10);
}
