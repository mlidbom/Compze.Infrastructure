using System.Diagnostics;
using Compze.DbPool;
using Compze.DependencyInjection;
using Compze.DependencyInjection.Abstractions;
using Compze.DependencyInjection.Autofac;
using Compze.DependencyInjection.Microsoft;
using Compze.Internals.Sql.Common.Commands;
using Compze.Internals.Sql.Common.ProcessLocks;
using Compze.Internals.Sql.MicrosoftSql.Connections;
using Compze.Internals.Sql.MicrosoftSql.Schema;
using Compze.Internals.Sql.MicrosoftSql.Wiring;
using Compze.Internals.Sql.MySql.Connections;
using Compze.Internals.Sql.MySql.Schema;
using Compze.Internals.Sql.MySql.Wiring;
using Compze.Internals.Sql.PostgreSql.Connections;
using Compze.Internals.Sql.PostgreSql.Schema;
using Compze.Internals.Sql.PostgreSql.Wiring;
using Compze.Internals.Sql.SerializedData;
using Compze.Internals.Sql.SerializedData.Wiring;
using Compze.SerializedData;
using Compze.Sql.MicrosoftSql.Testing;
using Compze.Sql.MicrosoftSql.Wiring;
using Compze.Sql.MySql.Testing;
using Compze.Sql.MySql.Wiring;
using Compze.Sql.PostgreSql.Testing;
using Compze.Sql.PostgreSql.Wiring;
using Compze.Sql.Testing;
using Compze.TypeIdentifiers;
using Xunit;

namespace Compze.Sql.Specifications.TestInfrastructure;

///<summary>The base of the specifications of what builds of an application do with the serialized data of the domain database they share:<br/>
/// a test database on the sql layer the current test runs on, and containers of builds of the application, each of which declares the<br/>
/// database and <see cref="TheSpecificationsStore"/> in it, as an application's container declares its stores.</summary>
///<remarks>A build declares the version of this assembly's serialized data that <see cref="StoredTypes"/> declares, 1, unless it overrides<br/>
/// it, as an earlier or a later build of the assembly would declare another.</remarks>
public abstract class BuildsSharingADomainDatabase : IAsyncLifetime
{
   const string DatabaseName = "Receipts";

   readonly IDependencyInjectionContainer _root;
   readonly List<IDependencyInjectionContainer> _builds = [];

   protected BuildsSharingADomainDatabase(TestDatabaseSchemas schemas = TestDatabaseSchemas.CreatedByPool)
   {
      var builder = NewContainerBuilder();
      _ = EachSqlLayerTheoryAttribute.SqlLayer switch
      {
         SqlLayer.MsSql => builder.Registrar.MsSqlTestDatabases(schemas),
         SqlLayer.MySql => builder.Registrar.MySqlTestDatabases(schemas),
         SqlLayer.PgSql => builder.Registrar.PgSqlTestDatabases(schemas),
         _              => throw new UnreachableException($"{EachSqlLayerTheoryAttribute.SqlLayer} is not a {nameof(SqlLayer)}.")
      };
      _root = builder.Build();
   }

   ///<summary>The specification's act, once the specification is constructed.</summary>
   public virtual ValueTask InitializeAsync() => ValueTask.CompletedTask;

   public async ValueTask DisposeAsync()
   {
      foreach(var build in Enumerable.Reverse(_builds)) await build.DisposeAsync();
      await _root.DisposeAsync();
      GC.SuppressFinalize(this);
   }

   ///<summary>A container of a build that declares and stores this assembly's serialized data at the chosen versions.</summary>
   ///<param name="version">The declared version. Defaults to <see cref="StoredTypes.TheBuildsVersion"/>.</param>
   ///<param name="minimumSupportedVersion">The earliest version the build can migrate from when overriding the declared version.</param>
   ///<param name="storesAt">Supply an earlier build's versions to store values as it did.</param>
   ///<param name="typeMap">The container's type map. Defaults to this assembly's types.</param>
   ///<param name="alsoRegister">Additional registrations for this build.</param>
   protected IDependencyInjectionContainer ABuild(int? version = null, int minimumSupportedVersion = 0, SerializedDataVersions? storesAt = null, ITypeMap? typeMap = null,
                                                  Action<IComponentRegistrar>? alsoRegister = null)
   {
      var builder = _root.CreateCloneContainerBuilder();
      var registrar = builder.Registrar;
      registrar.Register(Singleton.For<ITypeMap>().Instance(typeMap ?? new TypeMapBuilder().MapTypesFromAssemblyContaining<Receipt>().Build()));
      var schemaCreationSql = TheSpecificationsStore.SchemaCreationSql(EachSqlLayerTheoryAttribute.SqlLayer);
      _ = EachSqlLayerTheoryAttribute.SqlLayer switch
      {
         SqlLayer.MsSql => registrar.MsSqlDomainDatabase(DatabaseName)
                                    .MsSqlDatabaseProcessLocks()
                                    .MsSqlSchemaContribution(schemaCreationSql)
                                    .Register(Singleton.For<DomainDatabaseConnections>().CreatedBy((IMsSqlConnectionPool pool, MsSqlSqlLayerSchemaManager schemaManager) => new DomainDatabaseConnections.MsSql(pool, schemaManager))),
         SqlLayer.MySql => registrar.MySqlDomainDatabase(DatabaseName)
                                    .MySqlDatabaseProcessLocks()
                                    .MySqlSchemaContribution(schemaCreationSql)
                                    .Register(Singleton.For<DomainDatabaseConnections>().CreatedBy((IMySqlConnectionPool pool, MySqlSqlLayerSchemaManager schemaManager) => new DomainDatabaseConnections.MySql(pool, schemaManager))),
         SqlLayer.PgSql => registrar.PgSqlDomainDatabase(DatabaseName)
                                    .PgSqlDatabaseProcessLocks()
                                    .PgSqlSchemaContribution([schemaCreationSql])
                                    .Register(Singleton.For<DomainDatabaseConnections>().CreatedBy((IPgSqlConnectionPool pool, PgSqlSqlLayerSchemaManager schemaManager) => new DomainDatabaseConnections.PgSql(pool, schemaManager))),
         _              => throw new UnreachableException($"{EachSqlLayerTheoryAttribute.SqlLayer} is not a {nameof(SqlLayer)}.")
      };
      registrar.Register(Singleton.For<TheSpecificationsStore>()
                                  .CreatedBy((DomainDatabaseConnections database, ITypeMap map, IDatabaseProcessLocks processLocks) => new TheSpecificationsStore(database, map, processLocks, storesAt)))
               .SerializedDataStore(Singleton.ForSet<ISerializedDataStoreMigrator>()
                                             .CreatedBy((ITypeMap map, IDatabaseProcessLocks processLocks) => new TheSpecificationsStoresMigrator(map, processLocks)));
      if(version is {} declared) registrar.OverrideSerializedDataVersionOfAssemblyContaining<Receipt>(declared, minimumSupportedVersion);
      alsoRegister?.Invoke(registrar);

      var build = builder.Build();
      _builds.Add(build);
      return build;
   }

   ///<summary>A container cloned from <paramref name="build"/>, as Compze's hosting clones an endpoint's container.</summary>
   protected IDependencyInjectionContainer ACloneOf(IDependencyInjectionContainer build)
   {
      var clone = build.CreateCloneContainerBuilder().Build();
      _builds.Add(clone);
      return clone;
   }

   ///<summary>A container of a build that declares version 0 of this assembly's serialized data, as a build before every change it declares,<br/>
   /// whose store stores values as that build did.</summary>
   protected IDependencyInjectionContainer ABuildOfVersion0() => ABuild(version: 0, storesAt: StoredTypes.ThisAssemblyAt(0));

   ///<summary>The <see cref="InvalidOperationException"/> by which <paramref name="action"/> refuses what it is asked, as a container refuses a<br/>
   /// database and a migrator refuses to migrate one: null if it returns. Any other exception it throws fails the specification.</summary>
   protected static InvalidOperationException? RefusalOf(Action action)
   {
      try
      {
         action();
         return null;
      }
      catch(InvalidOperationException refusal)
      {
         return refusal;
      }
   }

   ///<summary>As <see cref="RefusalOf"/>, for an <paramref name="action"/> that completes later.</summary>
   protected static async Task<InvalidOperationException?> RefusalOfAsync(Func<Task> action)
   {
      try
      {
         await action();
         return null;
      }
      catch(InvalidOperationException refusal)
      {
         return refusal;
      }
   }

   ///<summary>Deletes every row of every table of the database, as a test database pool empties a database it lends again.</summary>
   protected async Task DeleteEveryRowAsync()
   {
      await using var connection = await _root.RootResolver.Resolve<IDbPool>().GetDatabase(DatabaseName).OpenConnectionAsync(CancellationToken.None);
      foreach(var table in await ReadAsync(connection, SelectTheTables))
      {
         await using var delete = connection.CreateCommand();
#pragma warning disable CA2100 // The table names come from the database's own catalog.
         delete.CommandText = $"DELETE FROM {table}";
#pragma warning restore CA2100
         await delete.ExecuteNonQueryAsync();
      }
   }

   ///<summary>Executes <paramref name="statement"/> in the database, as an administrator would by hand.</summary>
   protected async Task ExecuteByHandAsync(string statement)
   {
      await using var connection = await _root.RootResolver.Resolve<IDbPool>().GetDatabase(DatabaseName).OpenConnectionAsync(CancellationToken.None);
      await using var command = connection.CreateCommand();
      command.SetCommandText(statement);
      await command.ExecuteNonQueryAsync();
   }

   ///<summary>Reads the store's rows directly, even when a failed migration has left the database marked and no new container can use it.</summary>
   protected async Task<IReadOnlyList<string>> StoredJsonInIdOrderAsync()
   {
      await using var connection = await _root.RootResolver.Resolve<IDbPool>().GetDatabase(DatabaseName).OpenConnectionAsync(CancellationToken.None);
      return await ReadAsync(connection, $"SELECT Json FROM {TheSpecificationsStore.TableName} ORDER BY Id");
   }

   static async Task<IReadOnlyList<string>> ReadAsync(System.Data.Common.DbConnection connection, string query)
   {
      await using var command = connection.CreateCommand();
      command.SetCommandText(query);
      await using var reader = await command.ExecuteReaderAsync();
      var values = new List<string>();
      while(await reader.ReadAsync()) values.Add(reader.GetString(0));
      return values;
   }

   ///<summary>SQL that selects the name of every table of the database, quoted as a statement names it, as a test database pool lists them.</summary>
   static string SelectTheTables => EachSqlLayerTheoryAttribute.SqlLayer switch
   {
      SqlLayer.MsSql => "SELECT QUOTENAME(SCHEMA_NAME(schema_id)) + '.' + QUOTENAME(name) FROM sys.tables WHERE is_ms_shipped = 0",
      SqlLayer.MySql => "SELECT CONCAT('`', REPLACE(TABLE_NAME, '`', '``'), '`') FROM information_schema.TABLES WHERE TABLE_SCHEMA = DATABASE() AND TABLE_TYPE = 'BASE TABLE'",
      SqlLayer.PgSql => "SELECT format('%I.%I', schemaname, tablename) FROM pg_tables WHERE schemaname NOT IN ('pg_catalog', 'information_schema') AND schemaname !~ '^pg_(toast|temp)'",
      _              => throw new UnreachableException($"{EachSqlLayerTheoryAttribute.SqlLayer} is not a {nameof(SqlLayer)}.")
   };

   static IContainerBuilder NewContainerBuilder() => EachSqlLayerTheoryAttribute.Container switch
   {
      Container.Microsoft => new MicrosoftContainerBuilder(),
      Container.Autofac   => new AutofacContainerBuilder(),
      _                   => throw new UnreachableException($"{EachSqlLayerTheoryAttribute.Container} is not a {nameof(Container)}.")
   };
}
