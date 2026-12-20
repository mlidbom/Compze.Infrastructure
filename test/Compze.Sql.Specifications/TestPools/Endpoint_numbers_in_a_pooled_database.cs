using Compze.DependencyInjection;
using Compze.Internals.Sql.Common.TestPools;
using Compze.Must;
using Compze.Sql.Specifications.TestInfrastructure;
using Compze.Sql.Testing;

namespace Compze.Sql.Specifications.TestPools;

public class Endpoint_numbers_in_a_pooled_database : BuildsSharingADomainDatabase
{
   [EachSqlLayerTheory] public void numbers_start_at_one_and_survive_restarts_in_the_same_pool()
   {
      var orders = Guid.NewGuid();
      var shipping = Guid.NewGuid();
      var database = ABuild().RootResolver.Resolve<PooledDomainDatabase>();
      database.GetOrAssignEndpointNumber(orders).Must().Be(1);
      database.GetOrAssignEndpointNumber(shipping).Must().Be(2);

      var restarted = ABuild().RootResolver.Resolve<PooledDomainDatabase>();
      restarted.GetOrAssignEndpointNumber(shipping).Must().Be(2);
      restarted.GetOrAssignEndpointNumber(orders).Must().Be(1);
   }

   public class When_the_pool_leaves_schema_creation_to_the_application : BuildsSharingADomainDatabase
   {
      public When_the_pool_leaves_schema_creation_to_the_application() : base(TestDatabaseSchemas.CreatedByTheirUsers) {}

      [EachSqlLayerTheory] public void no_endpoint_number_is_assigned() =>
         ABuild().RootResolver.Resolve<PooledDomainDatabase>().GetOrAssignEndpointNumber(Guid.NewGuid()).Must().BeNull();
   }
}
