namespace Compze.Internals.Sql.Common._internal.Schema;

///<summary>The schema of a container's domain database, as its engine's schema manager creates it before the database's first use: what<br/>
/// uses the database without the engine's own types, such as a migration of its serialized data, has it created through this.</summary>
interface IDomainDatabaseSchema
{
   ///<summary>Creates the schema and makes the container's <see cref="IFirstUseCheck"/>s, unless that has been done, blocking the calling<br/>
   /// thread until it is.</summary>
   void EnsureSchemaInitialized();
}
