using Compze.Contracts;
using Compze.DependencyInjection;
using Compze.DependencyInjection.Abstractions;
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
      /// database's schema, also before its migrator can migrate anything, in which case the migrator refuses every migration. A<br/>
      /// container none of whose stores calls it is not checked, and has no <see cref="ISerializedDataMigrator"/>.</remarks>
      ///<remarks>The container must declare its domain database first, such as with <c>PgSqlDomainDatabase(...)</c>, and have an<br/>
      /// <see cref="ITypeMap"/>: the assemblies it maps types of are those whose versions it checks.</remarks>
      ///<param name="migrator">The store's migrator, registered as a member of a set: <c>Singleton.ForSet&lt;ISerializedDataStoreMigrator&gt;().CreatedBy(...)</c>.</param>
      public IComponentRegistrar SerializedDataStore(ComponentRegistration<ISerializedDataStoreMigrator> migrator)
      {
         //review-naming: SerializedDataStore, the registrar method each store's SQL layer calls.
         Argument.Assert(migrator.IsComponentSetMember, () => "A store's migrator is registered as a member of the container's set of them: Singleton.ForSet<ISerializedDataStoreMigrator>().");
         @this.Register(migrator);
         if(@this.IsRegistered<ISerializedDataMigrator>()) return @this;

         return @this.Register(Singleton.For<SerializedDataOfTheBuild>()
                                        .CreatedBy((ITypeMap typeMap, IComponentSet<SerializedDataVersionOverride> overrides) => new SerializedDataOfTheBuild(typeMap, overrides)),
                               Singleton.For<SerializedDataVersionsCheck>()
                                        .CreatedBy((SerializedDataOfTheBuild build, ISerializedDataDomainDatabase database) => new SerializedDataVersionsCheck(build, database)),
                               Singleton.ForSet<IFirstUseCheck>()
                                        .CreatedBy((SerializedDataVersionsCheck check) => check),
                               Singleton.For<ISerializedDataMigrator>()
                                        .CreatedBy((SerializedDataVersionsCheck check, SerializedDataOfTheBuild build, IDomainDatabaseSchema schema, ISerializedDataDomainDatabase database,
                                                    IComponentSet<ISerializedDataStoreMigrator> stores, TimeProvider clock)
                                                      => new SerializedDataMigrator(check, build, schema, database, stores, clock)));
      }
   }
}
