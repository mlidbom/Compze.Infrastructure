using Compze.DependencyInjection;
using Compze.DependencyInjection.Abstractions;
using Compze.Internals.Contracts;
using Compze.Internals.Sql.Common._internal.Schema;
using Compze.Internals.Sql.Common._internal.SerializedData;
using Compze.Internals.Sql.SerializedData._private;
using Compze.SerializedData;
using Compze.TypeIdentifiers;

namespace Compze.Internals.Sql.SerializedData.Wiring;

///<summary>Registers a store of serialized data in a container's domain database: <see cref="SerializedDataStore"/>.</summary>
public static class SerializedDataStoreRegistrar
{
   extension(IComponentRegistrar @this)
   {
      ///<summary>Registers <paramref name="migrator"/>, the <see cref="ISerializedDataStoreMigrator"/> of a store in the container's domain<br/>
      /// database, as a member of the container's set of them. The first call also has the container check, as it first uses the database,<br/>
      /// that the database's serialized data is at the versions the container's build declares, and registers the<br/>
      /// <see cref="ISerializedDataMigrator"/> that migrates the data of every registered store.</summary>
      ///<remarks>Every SQL layer of a Compze store that serializes a consumer's types calls it, where it contributes its tables to the<br/>
      /// database's schema. A store that can't be migrated yet registers a migrator that refuses every migration. A container none of<br/>
      /// whose stores calls it is not checked, and has no <see cref="ISerializedDataMigrator"/>.</remarks>
      ///<remarks>The container must declare its domain database first, such as with <c>PgSqlDomainDatabase(...)</c>, and have an<br/>
      /// <see cref="ITypeMap"/>. It checks the versions of all <see cref="ITypeMap.Assemblies"/>, even those that map no types.</remarks>
      ///<remarks>A container cloned from it uses its check and its migrator, as it uses its schema manager: a migrator resolved from the clone<br/>
      /// has the check wait that the schema manager makes, and the first use after the migration, through either container, is checked.</remarks>
      ///<param name="migrator">The store's migrator, registered as a member of a set: <c>Singleton.ForSet&lt;ISerializedDataStoreMigrator&gt;().CreatedBy(...)</c>.</param>
      public IComponentRegistrar SerializedDataStore(ComponentRegistration<ISerializedDataStoreMigrator> migrator)
      {
         //review-naming: SerializedDataStore, the registrar method each store's SQL layer calls.
         //refactor: It takes a registration that the store builds, and asserts that it is a set member. Taking the store's factory, as
         //   CreatedBy does, would make the wrong registration impossible to pass.
         Argument.Assert(migrator.IsComponentSetMember, () => "A store's migrator is registered as a member of the container's set of them: Singleton.ForSet<ISerializedDataStoreMigrator>().");
         @this.Register(migrator);
         if(@this.IsRegistered<ISerializedDataMigrator>()) return @this;

         return @this.Register(Singleton.For<SerializedDataOfTheBuild>()
                                        .DelegateToParentServiceLocatorWhenCloning()
                                        .CreatedBy((ITypeMap typeMap, IComponentSet<SerializedDataVersionOverride> overrides) => new SerializedDataOfTheBuild(typeMap, overrides)),
                               Singleton.For<SerializedDataVersionsCheck>()
                                        .DelegateToParentServiceLocatorWhenCloning()
                                        .CreatedBy((SerializedDataOfTheBuild build, ISerializedDataDomainDatabase database) => new SerializedDataVersionsCheck(build, database)),
                               Singleton.ForSet<IFirstUseCheck>()
                                        .CreatedBy((SerializedDataVersionsCheck check) => check),
                               Singleton.For<ISerializedDataMigrator>()
                                        .DelegateToParentServiceLocatorWhenCloning()
                                        .CreatedBy((SerializedDataVersionsCheck check, SerializedDataOfTheBuild build, IDomainDatabaseSchema schema, ISerializedDataDomainDatabase database,
                                                    IComponentSet<ISerializedDataStoreMigrator> stores, TimeProvider clock)
                                                      => new SerializedDataMigrator(check, build, schema, database, stores, clock)));
      }
   }
}
