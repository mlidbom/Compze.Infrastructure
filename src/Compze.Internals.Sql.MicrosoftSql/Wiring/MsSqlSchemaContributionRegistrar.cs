using Compze.DependencyInjection;
using Compze.DependencyInjection.Abstractions;
using Compze.Internals.Sql.Common._internal.Schema;
using Compze.Internals.Sql.Common._internal.SerializedData;
using Compze.Internals.Sql.Common.TestPools;
using Compze.Internals.Sql.MicrosoftSql.Connections;
using Compze.Internals.Sql.MicrosoftSql.Schema;

namespace Compze.Internals.Sql.MicrosoftSql.Wiring;

public static class MsSqlSchemaContributionRegistrar
{
   extension(IComponentRegistrar @this)
   {
      ///<summary>Contributes <paramref name="schemaCreationSql"/> — one feature backend's <see cref="_private.MsSqlSchemaContribution"/> —<br/>
      /// to the schema of the database behind the endpoint's <see cref="IMsSqlConnectionPool"/>, and on the first contribution registers the<br/>
      /// <see cref="MsSqlSqlLayerSchemaManager"/> that creates every contributed schema in a single batch before the database's first use.<br/>
      /// Called by each MS SQL feature backend's registration — never by a composing layer, which stays ignorant of schemas entirely.</summary>
      public IComponentRegistrar MsSqlSchemaContribution(string schemaCreationSql)
      {
         @this.Register(Singleton.ForSet<_private.MsSqlSchemaContribution>()
                                 .CreatedBy(() => new _private.MsSqlSchemaContribution(schemaCreationSql)));

         return @this.SchemaManagerOnTheFirstContribution();
      }

      ///<summary>The overload for schema-creation sql that only exists once the container can say what the tables are named —<br/>
      /// e.g. Tessaging's per-endpoint prefixed table-set: <paramref name="schemaCreationSql"/> is invoked at resolution time<br/>
      /// with the container's <typeparamref name="TTableNames"/>.</summary>
      public IComponentRegistrar MsSqlSchemaContribution<TTableNames>(Func<TTableNames, string> schemaCreationSql) where TTableNames : class
      {
         @this.Register(Singleton.ForSet<_private.MsSqlSchemaContribution>()
                                 .CreatedBy((TTableNames tableNames) => new _private.MsSqlSchemaContribution(schemaCreationSql(tableNames))));

         return @this.SchemaManagerOnTheFirstContribution();
      }

      ///<summary>Registers the <see cref="MsSqlSqlLayerSchemaManager"/> once, also as the database's <see cref="IDomainDatabaseSchema"/>, with the<br/>
      /// record of the database's serialized data: its tables, contributed to the schema, and the <see cref="ISerializedDataDomainDatabase"/><br/>
      /// that reads and writes it. When the container's domain database comes from a test database pool that sets the schema up, the manager<br/>
      /// hands the contributed statements to the pool as it is created, and has none left to run. It makes the container's<br/>
      /// <see cref="IFirstUseCheck"/>s either way.</summary>
      IComponentRegistrar SchemaManagerOnTheFirstContribution()
      {
         if(!@this.IsRegistered<MsSqlSqlLayerSchemaManager>())
         {
            var schemaManager = Singleton.For<MsSqlSqlLayerSchemaManager>().DelegateToParentServiceLocatorWhenCloning();
            @this.Register(@this.IsRegistered<PooledDomainDatabase>()
                              ? schemaManager.CreatedBy((IMsSqlConnectionPool connectionPool, IComponentSet<_private.MsSqlSchemaContribution> contributions, IComponentSet<IFirstUseCheck> firstUseChecks, PooledDomainDatabase database)
                                                           => new MsSqlSqlLayerSchemaManager(connectionPool, database.StatementsLeftToTheContainer(StatementsOf(contributions)), [..firstUseChecks]))
                              : schemaManager.CreatedBy((IMsSqlConnectionPool connectionPool, IComponentSet<_private.MsSqlSchemaContribution> contributions, IComponentSet<IFirstUseCheck> firstUseChecks)
                                                           => new MsSqlSqlLayerSchemaManager(connectionPool, StatementsOf(contributions), [..firstUseChecks])),
                           Singleton.ForSet<_private.MsSqlSchemaContribution>()
                                    .CreatedBy(() => new _private.MsSqlSchemaContribution(_private.MsSqlSerializedDataDomainDatabase.SchemaCreationSql)),
                           Singleton.For<IDomainDatabaseSchema>()
                                    .CreatedBy((MsSqlSqlLayerSchemaManager schemaManager) => schemaManager),
                           Singleton.For<ISerializedDataDomainDatabase>()
                                    .CreatedBy((IMsSqlConnectionPool connectionPool) => new _private.MsSqlSerializedDataDomainDatabase(connectionPool)));
         }

         return @this;
      }
   }

   static IReadOnlyList<string> StatementsOf(IComponentSet<_private.MsSqlSchemaContribution> contributions) => [..contributions.Select(it => it.SchemaCreationSql)];
}
