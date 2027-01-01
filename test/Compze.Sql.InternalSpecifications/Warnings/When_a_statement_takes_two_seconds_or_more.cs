using System.Diagnostics;
using Compze.Internals.Logging;
using Compze.Internals.Logging.Testing;
using Compze.Must;
using Compze.Sql.InternalSpecifications.TestInfrastructure;

#pragma warning disable IDE1006 //Reviewed OK: Test Naming Styles

namespace Compze.Sql.InternalSpecifications.Warnings;

///<summary>A statement that keeps its database server busy for longer than two seconds, run through a sql layer's connection pool.</summary>
///<remarks>The cases of the other sql layers run beside this one, so each finds the lines about its own statement by the statement's mark.</remarks>
public class When_a_statement_takes_two_seconds_or_more : IAsyncDisposable
{
   readonly ILogRecorder _log = ILogRecorder.Start(LogLevel.Warning);
   readonly string _mark = $"slow-statement-{Guid.NewGuid():N}";
   readonly DomainDatabaseOnTheCurrentSqlLayer _database = DomainDatabaseOnTheCurrentSqlLayer.Named("SlowStatementDatabase");

   public When_a_statement_takes_two_seconds_or_more() =>
      _database.ExecuteNonQuery($"/* {_mark} */ " + EachSqlLayerTheoryAttribute.SqlLayer switch
      {
         SqlLayer.MsSql => "WAITFOR DELAY '00:00:02.2'",
         SqlLayer.MySql => "DO SLEEP(2.2)",
         SqlLayer.PgSql => "SELECT pg_sleep(2.2)",
         _              => throw new UnreachableException($"{EachSqlLayerTheoryAttribute.SqlLayer} is not a {nameof(SqlLayer)}.")
      });

   public ValueTask DisposeAsync()
   {
      _log.Dispose();
      return _database.DisposeAsync();
   }

   IEnumerable<IRecordedLogLine> LinesAboutThisStatement => _log.Lines.Where(it => it.RenderedMessage.Contains(_mark, StringComparison.Ordinal));

   [EachSqlLayerTheory] public void a_warning_says_how_long_the_statement_took_and_names_it() =>
      LinesAboutThisStatement.Must().HaveCount(1)
                             .Satisfy(it => it.All(line => line.Level == LogLevel.Warning && line.RenderedMessage.StartsWith("A SQL statement took", StringComparison.Ordinal)));
}
