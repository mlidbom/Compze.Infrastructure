using Compze.Internals.Sql.Common._internal;

namespace Compze.Internals.Sql.Common.TestPools;

///<summary>A container's domain database drawn from a test database pool: the database reserved for its name, in the pool of the root<br/>
/// container. Only the pool's branch of a domain database declaration registers it, so what registers after the declaration can tell<br/>
/// a pooled domain database from a production one, which application configuration or the declaration's connection string names.</summary>
public sealed class PooledDomainDatabase
{
   readonly PooledDatabases _pool;
   readonly string _reservationName;

   internal PooledDomainDatabase(PooledDatabases pool, string reservationName)
   {
      _pool = pool;
      _reservationName = reservationName;
   }

   ///<summary>Returns the number assigned to <paramref name="endpointId"/> in this database, assigning the next number<br/>
   /// on first use, starting at 1. This lets the pool create tables in advance using the same numbers across tests.<br/>
   /// Returns null if the pool leaves schema creation to the caller.</summary>
   public int? GetOrAssignEndpointNumber(Guid endpointId) => _pool.GetOrAssignEndpointNumber(_reservationName, endpointId);

   ///<summary>Hands <paramref name="statements"/>, which create the tables of a container that uses this database, to the pool when it sets<br/>
   /// the schema up, and returns those the container's schema manager runs itself: see<br/>
   /// <see cref="PooledDatabases.StatementsLeftToTheContainer"/>.</summary>
   internal IReadOnlyList<string> StatementsLeftToTheContainer(IReadOnlyList<string> statements) => _pool.StatementsLeftToTheContainer(_reservationName, statements);
}
