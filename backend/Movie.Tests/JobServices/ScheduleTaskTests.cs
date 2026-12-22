using Microsoft.Extensions.Logging.Abstractions;
using Movie.JobServices;
using Movie.JobServices.Contracts;

namespace Movie.Tests.JobServices;

public class ScheduleTaskTests
{
    private const string OnceAYear = "0 0 1 1 *";
    private const string Never = "0 0 30 2 *";

    [Fact]
    public async Task Disabled_job_never_runs()
    {
        CountingJob job = new();
        ScheduleTask<CountingJob> task = Create(job, enabled: false, OnceAYear, runOnStartup: true);

        await task.StartAsync(default);
        await task.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(0, job.Runs);
    }

    [Fact]
    public async Task Job_runs_at_startup_when_configured_and_stops_with_the_app()
    {
        CountingJob job = new();
        ScheduleTask<CountingJob> task = Create(job, enabled: true, OnceAYear, runOnStartup: true);

        await task.StartAsync(default);
        await job.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await task.StopAsync(default).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(1, job.Runs);
        Assert.True(task.ExecuteTask!.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task Job_waits_for_its_time_when_not_run_at_startup()
    {
        CountingJob job = new();
        ScheduleTask<CountingJob> task = Create(job, enabled: true, OnceAYear, runOnStartup: false);

        await task.StartAsync(default);
        await Task.Delay(100);
        await task.StopAsync(default);

        Assert.Equal(0, job.Runs);
    }

    [Fact]
    public async Task Failing_job_does_not_crash_the_app()
    {
        CountingJob job = new() { Error = new InvalidOperationException("boom") };
        ScheduleTask<CountingJob> task = Create(job, enabled: true, Never, runOnStartup: true);

        await task.StartAsync(default);
        await task.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(1, job.Runs);
    }

    [Fact]
    public void Missing_cron_pattern_is_reported_at_startup()
        => Assert.Throws<NullReferenceException>(() => Create(new CountingJob(), enabled: true, cron: null, runOnStartup: false));

    private static ScheduleTask<CountingJob> Create(CountingJob job, bool enabled, string? cron, bool runOnStartup)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JobServices:CountingJob:Enabled"] = enabled.ToString(),
            ["JobServices:CountingJob:CronPattern"] = cron,
            ["JobServices:CountingJob:RunOnStratUp"] = runOnStartup.ToString()
        }).Build();

        IServiceScopeFactory scopes = new ServiceCollection().AddSingleton(job).BuildServiceProvider()
            .GetRequiredService<IServiceScopeFactory>();

        return new ScheduleTask<CountingJob>(NullLogger<ScheduleTask<CountingJob>>.Instance, configuration, scopes);
    }

    private sealed class CountingJob : IScheduleTask
    {
        public int Runs { get; private set; }
        public Exception? Error { get; init; }
        public TaskCompletionSource Started { get; } = new();

        public Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Runs++;
            Started.TrySetResult();
            return Error == null ? Task.CompletedTask : Task.FromException(Error);
        }
    }
}
