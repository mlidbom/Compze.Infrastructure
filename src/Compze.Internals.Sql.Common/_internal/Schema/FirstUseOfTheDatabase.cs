using Compze.Threading.ResourceAccess;
using Session = Compze.Internals.Sql.Common.Connections.ICompzeDbConnection<System.Data.Common.DbCommand, System.Data.Common.DbDataReader>;

namespace Compze.Internals.Sql.Common._internal.Schema;

///<summary>What a container does to its domain database before its first use of it, which every engine's schema manager does through<br/>
/// it: create the database's schema, and then make the container's <see cref="IFirstUseCheck"/>s, each once, on a session that holds the<br/>
/// schema-creation lock.</summary>
///<remarks>A check that can't be made now, as while the container migrates the database, is made at the first use after that: until<br/>
/// then the schema is created, and the database used unchecked.</remarks>
///<remarks>A refusal holds: this use and every later one throws an <see cref="InvalidOperationException"/> that says why, as a refused<br/>
/// database stays refused for the container's lifetime. Any other failure, such as a dropped connection or a lock that timed out, is<br/>
/// thrown as it is, and what failed is done again at the next use.</remarks>
sealed class FirstUseOfTheDatabase
{
   //todo: Callers wait for the first use under the state's lock, whose timeout Compze.Threading gives it. A schema creation that waits
   //   longer than that for the server's schema-creation lock, as behind another process's slow creation, makes them time out.
   readonly IThreadShared<State> _state;
   readonly Action<Action<Session>> _holdingTheSchemaCreationLock;
   readonly Action<Session>? _createTheSchema;
   readonly IReadOnlyList<IFirstUseCheck> _checks;

   ///<param name="holdingTheSchemaCreationLock">Runs the work it is given on a session that holds the schema-creation lock.</param>
   ///<param name="createTheSchema">Creates the schema on such a session: null when there is nothing to create, as when a test database<br/>
   /// pool has set the schema up.</param>
   ///<param name="checks">The container's checks of the database.</param>
   internal FirstUseOfTheDatabase(Action<Action<Session>> holdingTheSchemaCreationLock, Action<Session>? createTheSchema, IReadOnlyList<IFirstUseCheck> checks)
   {
      _holdingTheSchemaCreationLock = holdingTheSchemaCreationLock;
      _createTheSchema = createTheSchema;
      _checks = checks;
      _state = IThreadShared.New(new State(schemaIsCreated: createTheSchema is null, checksAreMade: checks.Count == 0));
   }

   ///<summary>Creates the schema and makes the checks, unless that has been done, blocking the calling thread until it is. Throws when a<br/>
   /// check has refused the database.</summary>
   internal void Ensure() => _state.Locked(state =>
   {
      state.AssertNotRefused();
      var makeTheChecks = !state.ChecksAreMade && _checks.All(it => it.CanBeMadeNow);
      if(state.SchemaIsCreated && !makeTheChecks) return;

      string? refusal = null;
      _holdingTheSchemaCreationLock(session =>
      {
         if(!state.SchemaIsCreated) _createTheSchema!(session);
         if(makeTheChecks) refusal = FirstRefusal(session);
      });

      state.SchemaIsCreated = true;
      if(makeTheChecks) state.ChecksWereMade(refusal);
      state.AssertNotRefused();
   });

   string? FirstRefusal(Session session) => _checks.Select(check => check.WhyItRefusesTheDatabase(session)).FirstOrDefault(refusal => refusal is not null);

   ///<summary>What has been done of the first use: whether the schema is created and the checks are made, and why the database was<br/>
   /// refused, if it was.</summary>
   sealed class State(bool schemaIsCreated, bool checksAreMade)
   {
      string? _refusal;

      internal bool SchemaIsCreated { get; set; } = schemaIsCreated;
      internal bool ChecksAreMade { get; private set; } = checksAreMade;

      internal void ChecksWereMade(string? refusal)
      {
         ChecksAreMade = true;
         _refusal = refusal;
      }

      internal void AssertNotRefused()
      {
         if(_refusal is {} refusal) throw new InvalidOperationException(refusal);
      }
   }
}
