using Compze.Threading;
using Compze.Internals.Sql.Common._internal.Schema;
using Compze.Internals.Sql.Common.ProcessLocks;
using Compze.Internals.Sql.PostgreSql._private;
using Compze.Internals.Sql.PostgreSql.Connections;

namespace Compze.Internals.Sql.PostgreSql.Schema;

///<summary>Runs the supplied schema-creation statements against its database, outside any transaction — exactly once, on first touch.</summary>
///<remarks>For the domain database an endpoint joins the statements arrive as <see cref="PgSqlSchemaContribution"/>s, each feature backend's registration<br/>
/// contributing its own — so neither this plumbing nor any composing layer references or enumerates the feature backends.<br/>
/// Creating all tables together up front (before any business transaction takes a lock) is what keeps schema creation off the<br/>
/// hot path of a write/read-locked transaction.</remarks>
///<remarks>Each statement runs as a command of its own: Npgsql 9 sends the second and later statements of a synchronous command, and<br/>
/// flushes the whole command, from the thread pool, while the calling thread waits for the answer. With every pool thread busy, as<br/>
/// under many units of work at the database's first use, the server receives nothing until the pool adds a thread.<br/>
/// So each statement commits by itself, and a creation that fails part way leaves the statements before it done: every statement<br/>
/// may run more than once, as each endpoint and each process joining the database runs them all.</remarks>
public class PgSqlSqlLayerSchemaManager : IDomainDatabaseSchema
{
   //Several endpoints joining one domain database create their schemas concurrently - from one process or many - and the
   //scripts' IF-NOT-EXISTS guards are not concurrency-safe DDL. The engine's advisory lock serializes schema creation
   //across connections and processes. The lock is session-scoped, so a session of the creation's own holds it until it releases
   //it. See ProcessLocks.SessionScopedLock.
   //PostgreSQL scopes an advisory lock to the database it is taken in: the same key taken in two databases of one cluster is
   //two locks. So this lock serializes only the endpoints that share one domain database, never unrelated databases in the
   //cluster (verified on PostgreSQL 18, 2026-11-12): a constant key is enough.
   const string AcquireSchemaCreationLockSql = "SELECT pg_advisory_lock(hashtext('Compze.SchemaCreation')::bigint);";
   const string ReleaseSchemaCreationLockSql = "SELECT pg_advisory_unlock(hashtext('Compze.SchemaCreation')::bigint);";

   ///<summary>The name the database server shows for the session that creates the schema.</summary>
   const string ApplicationNameOfItsSession = "Compze schema creation";

   readonly SessionScopedLock<ICompzeNpgsqlConnection> _schemaCreationLock;
   readonly IReadOnlyList<string> _schemaCreationStatements;
   readonly IReadOnlyList<IFirstUseCheck> _firstUseChecks;
   readonly RunOnce _runOnce = new();

   internal PgSqlSqlLayerSchemaManager(IPgSqlConnectionPool connectionPool, IReadOnlyList<string> schemaCreationStatements, IReadOnlyList<IFirstUseCheck> firstUseChecks)
   {
      _schemaCreationLock = connectionPool.ASessionScopedLock(ApplicationNameOfItsSession,
                                                              session => session.ExecuteNonQuery(AcquireSchemaCreationLockSql),
                                                              session => session.ExecuteNonQuery(ReleaseSchemaCreationLockSql));
      _schemaCreationStatements = schemaCreationStatements;
      _firstUseChecks = firstUseChecks;
   }

   ///<summary>Creates the schema and then makes the container's <see cref="IFirstUseCheck"/>s, if this is the first call, or waits until<br/>
   /// the first call has, blocking the calling thread either way. A check that refuses the database makes this call, and every later<br/>
   /// one, throw. Does nothing when it has neither statements to run nor checks to make, as when a test database pool sets the schema<br/>
   /// up and nothing of the container checks the database.</summary>
   ///<remarks>Synchronous for every caller, the asynchronous SQL layers' too, which wait for it only once, as the database is first used:<br/>
   /// a call waiting for another's creation then blocks on a signal that the creating thread gives, and neither needs a free thread-pool<br/>
   /// thread. Blocking on an asynchronous creation instead needed one for each of its continuations, while many units of work at once<br/>
   /// could hold every pool thread, each blocked waiting for the creation.</remarks>
   public void EnsureSchemaInitialized()
   {
      if(NothingToDo) return;
      //todo: (Magnus, 2026-11-24) Restore asynchronous creation for the asynchronous callers, the Tessaging SQL layers, whose
      //   InitAsync now blocks its thread on this once. A synchronous caller must still never block on a creation that runs
      //   asynchronously: it would need a free thread-pool thread for each of the creation's continuations, the starvation described
      //   above. That needs a run-once in Compze.Threading that serves both kinds of caller, which RunOnce,
      //   whose action is synchronous, does not.
      _runOnce.RunIfFirstCall(() => _schemaCreationLock.Holding(session =>
      {
         foreach(var statement in _schemaCreationStatements) session.ExecuteNonQuery(statement);
         foreach(var check in _firstUseChecks) check.Check(session);
      }));
   }

   ///<summary>Whether it has neither statements to run, as when a test database pool takes them to set the schema up, nor checks to make.</summary>
   bool NothingToDo => _schemaCreationStatements.Count == 0 && _firstUseChecks.Count == 0;
}
