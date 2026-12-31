using Microsoft.EntityFrameworkCore.Diagnostics;

namespace J4JSoftware.BlazorSupport;

using System.Data.Common;

public sealed class SqlitePragmaInterceptor(int busyTimeoutMs = 5000) : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        ApplyPragmas(connection);
        base.ConnectionOpened(connection, eventData);
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        await ApplyPragmasAsync(connection, cancellationToken);
        await base.ConnectionOpenedAsync(connection, eventData, cancellationToken);
    }

    private void ApplyPragmas(DbConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = $"""
                           PRAGMA busy_timeout = {busyTimeoutMs};
                           PRAGMA synchronous = NORMAL;
                           """;
        cmd.ExecuteNonQuery();
    }

    private async Task ApplyPragmasAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = $"""
                           PRAGMA busy_timeout = {busyTimeoutMs};
                           PRAGMA synchronous = NORMAL;
                           """;
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }
}