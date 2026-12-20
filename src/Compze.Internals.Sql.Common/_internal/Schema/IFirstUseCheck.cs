using Compze.Internals.Sql.Common.Connections;

namespace Compze.Internals.Sql.Common._internal.Schema;

///<summary>A check that a container makes of its domain database as it first uses it, such as whether the database's stored data is at<br/>
/// the versions that the container's build declares. A container's schema manager makes each check registered in the container, once,<br/>
/// right after it has created the schema, and before anything of the container uses the database: see <see cref="FirstUseOfTheDatabase"/>.</summary>
///<remarks>It runs on a session that holds the schema-creation lock, so that the checks of the containers that use the database, in any<br/>
/// process, run one at a time. It runs also when a test database pool has set the schema up, and the schema manager has no statements of<br/>
/// its own to run. A check that refuses the database refuses every later use of it through the container too.</remarks>
interface IFirstUseCheck
{
   ///<summary>Whether the check can be made now: false while it can't, as while the container migrates the database. The database is then<br/>
   /// used unchecked, and the check is made at the first use after it can be.</summary>
   bool CanBeMadeNow { get; }

   ///<summary>Checks the database on <paramref name="session"/>, which holds the schema-creation lock: why the container refuses the<br/>
   /// database, saying what to do, or null when it accepts it.</summary>
   ///<remarks>A failure to check, such as a dropped connection, throws: the check is then made again at the next use.</remarks>
   string? WhyItRefusesTheDatabase(ICompzeDbConnection<DbCommand, DbDataReader> session);
}
