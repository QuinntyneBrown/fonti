using System.Data.Common;
using System.Globalization;
using Fonti.Application.Imports;
using Fonti.Domain.Events;
using Microsoft.Data.Sqlite;
using Microsoft.Data.SqlClient;
using Npgsql;

namespace Fonti.Infrastructure.Imports;

/// <summary>
/// The fonti_events table in a SQLite file, a PostgreSQL database or a SQL Server database, keyed by
/// externalId with a column for each field of Oggio's format (L2-022). One file is one transaction (L2-021).
/// </summary>
public sealed class DatabaseTargets : IImportTargets
{
    /// <summary>The columns in Oggio's order, with their kind: text, int or number.</summary>
    private static readonly (string Name, string Kind)[] Columns =
    [
        ("externalId", "key"), ("title", "text"), ("start", "text"), ("end", "text"), ("venue", "text"), ("area", "text"),
        ("organiser", "text"), ("ageMin", "int"), ("ageMax", "int"), ("price", "number"), ("category", "text"),
        ("url", "text"), ("image", "text"),
    ];

    public async Task<IEventTable> OpenAsync(ImportTarget target, string? connection, CancellationToken cancellationToken)
    {
        DbConnection database = target.Kind switch
        {
            ImportTarget.Sqlite => new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = target.Path, Pooling = false }.ToString()),
            ImportTarget.Postgres => new NpgsqlConnection(connection),
            ImportTarget.SqlServer => new SqlConnection(connection),
            _ => throw new InvalidOperationException($"Unknown kind {target.Kind}."),
        };
        try
        {
            if (target.Kind == ImportTarget.Sqlite)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target.Path)!);
            }

            await database.OpenAsync(cancellationToken);
            var transaction = await database.BeginTransactionAsync(cancellationToken);
            var table = new Table(database, transaction);
            await table.ExecuteAsync(Create(target.Kind), cancellationToken);
            return table;
        }
        catch
        {
            await database.DisposeAsync();
            throw;
        }
    }

    private static string Create(string kind)
    {
        var columns = string.Join(", ", Columns.Select(c => $"\"{c.Name}\" {Type(kind, c.Kind)}{(c.Kind == "key" ? " PRIMARY KEY" : string.Empty)}"));
        var create = $"CREATE TABLE fonti_events ({columns})";
        return kind == ImportTarget.SqlServer
            ? $"IF OBJECT_ID(N'fonti_events', N'U') IS NULL {create}"
            : create.Replace("CREATE TABLE", "CREATE TABLE IF NOT EXISTS", StringComparison.Ordinal);
    }

    private static string Type(string database, string kind) => (database, kind) switch
    {
        (ImportTarget.SqlServer, "key") => "nvarchar(450)",
        (ImportTarget.SqlServer, "text") => "nvarchar(max)",
        (ImportTarget.SqlServer, "int") => "int",
        (ImportTarget.SqlServer, _) => "decimal(12, 2)",
        (_, "int") => "integer",
        (_, "number") => "numeric",
        _ => "text",
    };

    private sealed class Table(DbConnection database, DbTransaction transaction) : IEventTable
    {
        private static readonly string Names = string.Join(", ", Columns.Select(c => $"\"{c.Name}\""));

        public async Task<OggioEvent?> FindAsync(string externalId, CancellationToken cancellationToken)
        {
            await using var command = Command($"SELECT {Names} FROM fonti_events WHERE \"externalId\" = @externalId");
            Add(command, "externalId", externalId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            string? Text(int column) => reader.IsDBNull(column) ? null : reader.GetValue(column).ToString();
            int? Whole(int column) => reader.IsDBNull(column) ? null : Convert.ToInt32(reader.GetValue(column), CultureInfo.InvariantCulture);
            return new OggioEvent
            {
                ExternalId = Text(0)!,
                Title = Text(1),
                Start = Text(2),
                End = Text(3),
                Venue = Text(4),
                Area = Text(5),
                Organiser = Text(6),
                AgeMin = Whole(7),
                AgeMax = Whole(8),
                Price = reader.IsDBNull(9) ? null : Convert.ToDecimal(reader.GetValue(9), CultureInfo.InvariantCulture),
                Category = Text(10),
                Url = Text(11),
                Image = Text(12),
            };
        }

        public Task InsertAsync(OggioEvent found, CancellationToken cancellationToken) => WriteAsync(
            $"INSERT INTO fonti_events ({Names}) VALUES ({string.Join(", ", Columns.Select(c => "@" + c.Name))})", found, cancellationToken);

        public Task UpdateAsync(OggioEvent found, CancellationToken cancellationToken) => WriteAsync(
            $"UPDATE fonti_events SET {string.Join(", ", Columns.Skip(1).Select(c => $"\"{c.Name}\" = @{c.Name}"))} WHERE \"externalId\" = @externalId",
            found, cancellationToken);

        public Task CommitAsync(CancellationToken cancellationToken) => transaction.CommitAsync(cancellationToken);

        public async Task ExecuteAsync(string sql, CancellationToken cancellationToken)
        {
            await using var command = Command(sql);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        /// <summary>Disposing an uncommitted transaction rolls it back.</summary>
        public async ValueTask DisposeAsync()
        {
            await transaction.DisposeAsync();
            await database.DisposeAsync();
        }

        private async Task WriteAsync(string sql, OggioEvent found, CancellationToken cancellationToken)
        {
            await using var command = Command(sql);
            object?[] values =
            [
                found.ExternalId, found.Title, found.Start, found.End, found.Venue, found.Area, found.Organiser,
                found.AgeMin, found.AgeMax, found.Price, found.Category, found.Url, found.Image,
            ];
            foreach (var (column, value) in Columns.Zip(values))
            {
                Add(command, column.Name, value);
            }

            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private DbCommand Command(string sql)
        {
            var command = database.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            return command;
        }

        private static void Add(DbCommand command, string name, object? value)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = "@" + name;
            parameter.Value = value ?? DBNull.Value;
            command.Parameters.Add(parameter);
        }
    }
}
