using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace J4JSoftware.BlazorSupport.Services;

public enum EmailBroadcastState
{
    Queued,
    Sending,
    Completed,
    Cancelled
}

public sealed record EmailBroadcastJob(
    Guid JobId,
    string Subject,
    string BodyHtml,
    string FromAddress,
    IReadOnlyList<string> Recipients,
    int MaxEmailsPerMinute,
    DateTime CreatedUtc);

public sealed class EmailBroadcastStatus
{
    private int _sentCount;
    private int _failedCount;

    public required Guid JobId { get; init; }
    public required string Subject { get; init; }
    public required int TotalRecipients { get; init; }
    public required int MaxEmailsPerMinute { get; init; }
    public required DateTime CreatedUtc { get; init; }

    public EmailBroadcastState State { get; set; } = EmailBroadcastState.Queued;
    public DateTime? StartedUtc { get; set; }
    public DateTime? CompletedUtc { get; set; }
    public string? LastError { get; set; }

    public int SentCount => Volatile.Read(ref _sentCount);
    public int FailedCount => Volatile.Read(ref _failedCount);

    public void IncrementSent() => Interlocked.Increment(ref _sentCount);
    public void IncrementFailed(string? error)
    {
        Interlocked.Increment(ref _failedCount);
        if (!string.IsNullOrWhiteSpace(error))
            LastError = error;
    }

    public EmailBroadcastStatusSnapshot ToSnapshot() => new(
        JobId,
        Subject,
        State,
        TotalRecipients,
        SentCount,
        FailedCount,
        MaxEmailsPerMinute,
        CreatedUtc,
        StartedUtc,
        CompletedUtc,
        LastError);
}

public sealed record EmailBroadcastStatusSnapshot(
    Guid JobId,
    string Subject,
    EmailBroadcastState State,
    int TotalRecipients,
    int SentCount,
    int FailedCount,
    int MaxEmailsPerMinute,
    DateTime CreatedUtc,
    DateTime? StartedUtc,
    DateTime? CompletedUtc,
    string? LastError);

public interface IEmailBroadcastQueue
{
    EmailBroadcastStatusSnapshot Enqueue(
        string subject,
        string bodyHtml,
        string fromAddress,
        IReadOnlyList<string> recipients,
        int? maxEmailsPerMinute = null);

    IReadOnlyList<EmailBroadcastStatusSnapshot> GetStatuses();
    EmailBroadcastStatusSnapshot? GetStatus(Guid jobId);
    IAsyncEnumerable<EmailBroadcastJob> DequeueAllAsync(CancellationToken cancellationToken);
    EmailBroadcastStatus? TryGetMutableStatus(Guid jobId);
}

public sealed class EmailBroadcastQueue(IEmailFeatureSettings emailSettings) : IEmailBroadcastQueue
{
    private const int MaxRetainedStatuses = 20;

    private readonly Channel<EmailBroadcastJob> _channel = Channel.CreateUnbounded<EmailBroadcastJob>(
        new UnboundedChannelOptions { SingleReader = true });

    private readonly ConcurrentDictionary<Guid, EmailBroadcastStatus> _statuses = new();
    private readonly ConcurrentQueue<Guid> _order = new();

    public EmailBroadcastStatusSnapshot Enqueue(
        string subject,
        string bodyHtml,
        string fromAddress,
        IReadOnlyList<string> recipients,
        int? maxEmailsPerMinute = null)
    {
        var rate = maxEmailsPerMinute is > 0
            ? maxEmailsPerMinute.Value
            : (emailSettings.MaxEmailsPerMinute > 0 ? emailSettings.MaxEmailsPerMinute : 30);

        var jobId = Guid.NewGuid();
        var job = new EmailBroadcastJob(
            jobId,
            subject,
            bodyHtml,
            fromAddress,
            recipients,
            rate,
            DateTime.UtcNow);

        var status = new EmailBroadcastStatus
        {
            JobId = jobId,
            Subject = subject,
            TotalRecipients = recipients.Count,
            MaxEmailsPerMinute = rate,
            CreatedUtc = job.CreatedUtc
        };

        _statuses[jobId] = status;
        _order.Enqueue(jobId);

        while (_order.Count > MaxRetainedStatuses && _order.TryDequeue(out var oldId))
        {
            _statuses.TryRemove(oldId, out _);
        }

        if (!_channel.Writer.TryWrite(job))
        {
            throw new InvalidOperationException("Unable to enqueue email broadcast job.");
        }

        return status.ToSnapshot();
    }

    public IReadOnlyList<EmailBroadcastStatusSnapshot> GetStatuses() =>
        _statuses.Values
            .OrderByDescending(s => s.CreatedUtc)
            .Select(s => s.ToSnapshot())
            .ToList();

    public EmailBroadcastStatusSnapshot? GetStatus(Guid jobId) =>
        _statuses.TryGetValue(jobId, out var status) ? status.ToSnapshot() : null;

    public EmailBroadcastStatus? TryGetMutableStatus(Guid jobId) =>
        _statuses.TryGetValue(jobId, out var status) ? status : null;

    public IAsyncEnumerable<EmailBroadcastJob> DequeueAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}

public sealed class EmailBroadcastWorker(
    IEmailBroadcastQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<EmailBroadcastWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in queue.DequeueAllAsync(stoppingToken))
        {
            var status = queue.TryGetMutableStatus(job.JobId);
            if (status is not null)
            {
                status.State = EmailBroadcastState.Sending;
                status.StartedUtc = DateTime.UtcNow;
            }

            var delay = TimeSpan.FromMinutes(1.0 / Math.Max(1, job.MaxEmailsPerMinute));

            logger.LogInformation(
                "Starting email broadcast {JobId} ('{Subject}') to {Count} recipient(s) at up to {Rate}/min.",
                job.JobId,
                job.Subject,
                job.Recipients.Count,
                job.MaxEmailsPerMinute);

            try
            {
                for (var i = 0; i < job.Recipients.Count; i++)
                {
                    stoppingToken.ThrowIfCancellationRequested();

                    var recipient = job.Recipients[i];
                    try
                    {
                        await using var scope = scopeFactory.CreateAsyncScope();
                        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

                        await emailService.SendEmailAsync(
                            recipient,
                            job.Subject,
                            job.BodyHtml,
                            job.FromAddress);

                        status?.IncrementSent();
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        status?.IncrementFailed(ex.Message);
                        logger.LogWarning(
                            ex,
                            "Failed sending broadcast {JobId} to {Recipient}.",
                            job.JobId,
                            recipient);
                    }

                    if (i < job.Recipients.Count - 1)
                    {
                        await Task.Delay(delay, stoppingToken);
                    }
                }

                if (status is not null)
                {
                    status.State = EmailBroadcastState.Completed;
                    status.CompletedUtc = DateTime.UtcNow;
                }

                logger.LogInformation(
                    "Completed email broadcast {JobId}: {Sent} sent, {Failed} failed.",
                    job.JobId,
                    status?.SentCount ?? 0,
                    status?.FailedCount ?? 0);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                if (status is not null)
                {
                    status.State = EmailBroadcastState.Cancelled;
                    status.CompletedUtc = DateTime.UtcNow;
                }
                break;
            }
        }
    }
}

