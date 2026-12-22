namespace Movie.JobServices.Contracts;

public interface IScheduleTask
{
    Task ExecuteAsync(CancellationToken stoppingToken);
}