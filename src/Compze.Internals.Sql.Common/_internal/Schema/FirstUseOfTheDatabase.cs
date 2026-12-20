using Compze.Threading;
using Session = Compze.Internals.Sql.Common.Connections.ICompzeDbConnection<System.Data.Common.DbCommand, System.Data.Common.DbDataReader>;

namespace Compze.Internals.Sql.Common._internal.Schema;

///<summary>What a container does to its domain database before its first use of it, which every engine's schema manager does through<br/>
/// it: create the database's schema, and then make the container's <see cref="IFirstUseCheck"/>s, each once, on a session that holds the<br/>
/// schema-creation lock.</summary>
///<remarks>A check that can't be made now, as while the container migrates the database, is made at the first use after that: until<br/>
/// then the schema is created, and the database used unchecked.</remarks>
///<remarks>A failure, whether of the creation or of a check, holds: every later use throws it again, wrapped in an<br/>
/// <see cref="AggregateException"/>, as a refused database stays refused for the container's lifetime.</remarks>
sealed class FirstUseOfTheDatabase
{
   readonly IMonitor _monitor = IMonitor.New();
   readonly Action<Action<Session>> _holdingTheSchemaCreationLock;
   readonly Action<Session>? _createTheSchema;
   readonly IReadOnlyList<IFirstUseCheck> _checks;
   bool _schemaIsCreated;
   bool _checksAreMade;
   volatile bool _isDone;
   Exception? _failure;

   ///<param name="holdingTheSchemaCreationLock">Runs the work it is given on a session that holds the schema-creation lock.</param>
   ///<param name="createTheSchema">Creates the schema on such a session: null when there is nothing to create, as when a test database<br/>
   /// pool has set the schema up.</param>
   ///<param name="checks">The container's checks of the database.</param>
   internal FirstUseOfTheDatabase(Action<Action<Session>> holdingTheSchemaCreationLock, Action<Session>? createTheSchema, IReadOnlyList<IFirstUseCheck> checks)
   {
      _holdingTheSchemaCreationLock = holdingTheSchemaCreationLock;
      _createTheSchema = createTheSchema;
      _checks = checks;
      _schemaIsCreated = createTheSchema is null;
      _checksAreMade = checks.Count == 0;
      _isDone = _schemaIsCreated && _checksAreMade;
   }

   ///<summary>Creates the schema and makes the checks, unless that has been done, blocking the calling thread until it is.</summary>
   internal void Ensure()
   {
      if(_isDone) return;
      _monitor.Locked(() =>
      {
         if(_failure is {} earlierFailure) throw new AggregateException(earlierFailure);
         var makeTheChecks = !_checksAreMade && _checks.All(it => it.CanBeMadeNow);
         if(_schemaIsCreated && !makeTheChecks) return;
         try
         {
            _holdingTheSchemaCreationLock(session =>
            {
               if(!_schemaIsCreated) CreateTheSchema(session);
               if(makeTheChecks) MakeTheChecks(session);
            });
         }
         catch(Exception failure)
         {
            _failure = failure;
            throw;
         }
      });
   }

   void CreateTheSchema(Session session)
   {
      _createTheSchema!(session);
      _schemaIsCreated = true;
      _isDone = _checksAreMade;
   }

   void MakeTheChecks(Session session)
   {
      foreach(var check in _checks) check.Check(session);
      _checksAreMade = true;
      _isDone = true;
   }
}
