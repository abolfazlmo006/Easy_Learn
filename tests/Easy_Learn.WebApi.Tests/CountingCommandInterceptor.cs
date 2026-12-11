using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Counts the SQL commands EF sends through the connection so a test can prove a
/// lookup was served from a cache (no second query) or really hit the database.
/// </summary>
internal sealed class CountingCommandInterceptor : DbCommandInterceptor
{
    public int SelectCount { get; private set; }

    public List<string> Commands { get; } = new();

    public void Reset()
    {
        SelectCount = 0;
        Commands.Clear();
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Record(command);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object> result,
        CancellationToken cancellationToken = default)
    {
        Record(command);
        return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
    }

    private void Record(DbCommand command)
    {
        Commands.Add(command.CommandText);
        if (command.CommandText.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
        {
            SelectCount++;
        }
    }
}
