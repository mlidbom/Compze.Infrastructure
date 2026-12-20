using Compze.Internals.Sql.Common.Connections;

namespace Compze.Internals.Sql.Common._internal.Schema;

///<summary>A check that a container makes of its domain database as it first uses it, such as whether the database's stored data is at<br/>
/// the versions that the container's build declares. A container's schema manager runs each check registered in the container, once,<br/>
/// right after it has created the schema, and before anything of the container uses the database.</summary>
///<remarks>It runs on the session that created the schema, while that session holds the schema-creation lock, so that the checks of<br/>
/// the containers that use the database, in any process, run one at a time. It runs also when a test database pool has set the schema<br/>
/// up, and the schema manager has no statements of its own to run. A check that throws refuses the database: every later use of the<br/>
/// schema manager throws the same.</remarks>
interface IFirstUseCheck
{
   ///<summary>Checks the database on <paramref name="session"/>, which holds the schema-creation lock: throws to refuse it.</summary>
   void Check(ICompzeDbConnection<DbCommand, DbDataReader> session);
}
