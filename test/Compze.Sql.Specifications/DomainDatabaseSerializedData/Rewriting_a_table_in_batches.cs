using Compze.DependencyInjection;
using Compze.DependencyInjection.Abstractions;
using Compze.Internals.Sql.SerializedData;
using Compze.Must;
using Compze.SerializedData;
using Compze.Sql.Specifications.TestInfrastructure;
using Compze.TypeIdentifiers;

namespace Compze.Sql.Specifications.DomainDatabaseSerializedData;

///<summary>A store rewrites a table with <see cref="ISerializedDataMigration.RewriteInBatchesAsync{TKey,TRow}"/>. Its first full batch<br/>
/// ends at key zero, a key the next read must distinguish from the absence of a key on the first read.</summary>
public class Rewriting_a_table_in_batches : BuildsSharingADomainDatabase
{
   const int BatchSize = 1000;
   readonly Receipt _first = new(Guid.NewGuid(), accepted: true, refusalReason: null);
   readonly Receipt _next = new(Guid.NewGuid(), accepted: false, refusalReason: "Too late");

   [EachSqlLayerTheory]
   public async Task it_rewrites_every_row_once_and_stops_after_a_short_batch()
   {
      StoreAFullBatch().Store(1, _next);
      var build = ABuild();

      var result = await build.RootResolver.Resolve<ISerializedDataMigrator>().MigrateAsync();

      BatchReadsOf(build).Must().SequenceEqual([(null, BatchSize), (0, BatchSize)]);
      result.RewrittenValueCount.Must().Be(BatchSize + 1L);
      var store = build.RootResolver.Resolve<TheSpecificationsStore>();
      store.Read<Receipt>(0).Must().Be(_first);
      store.Read<Receipt>(1).Must().Be(_next);
      (await StoredJsonInIdOrderAsync()).Must().SequenceEqual(Enumerable.Repeat(store.JsonOf(0), BatchSize).Append(store.JsonOf(1)));
   }

   [EachSqlLayerTheory]
   public async Task for_an_empty_table_it_reads_once_and_rewrites_nothing()
   {
      ABuild().RootResolver.Resolve<TheSpecificationsStore>().Ids();
      var build = ABuild(version: 2);

      var result = await build.RootResolver.Resolve<ISerializedDataMigrator>().MigrateAsync();

      BatchReadsOf(build).Must().SequenceEqual([(null, BatchSize)]);
      result.RewrittenValueCount.Must().Be(0L);
      build.RootResolver.Resolve<TheSpecificationsStore>().Ids().Must().BeEmpty();
   }

   [EachSqlLayerTheory]
   public async Task after_two_full_batches_it_stops_at_the_first_empty_read()
   {
      StoreAFullBatch().StoreCopies(firstId: 1, count: BatchSize, _next);
      var build = ABuild();

      var result = await build.RootResolver.Resolve<ISerializedDataMigrator>().MigrateAsync();

      BatchReadsOf(build).Must().SequenceEqual([(null, BatchSize), (0, BatchSize), (BatchSize, BatchSize)]);
      result.RewrittenValueCount.Must().Be(2L * BatchSize);
      build.RootResolver.Resolve<TheSpecificationsStore>().Read<Receipt>(BatchSize).Must().Be(_next);
   }

   [EachSqlLayerTheory]
   public async Task a_failing_rewrite_rolls_back_its_batch_and_leaves_the_preceding_batch_committed()
   {
      var store = StoreAFullBatch();
      store.Store(1, _next);
      var original = store.JsonOf(1);
      var build = ABuild();
      var typeId = build.RootResolver.Resolve<ITypeMap>().GetId(typeof(Abbreviation)).CanonicalString;
      store.StoreJson(2, typeId, """{"Text":"Migration"}""");

      var failure = await RefusalOfAsync(() => build.RootResolver.Resolve<ISerializedDataMigrator>().MigrateAsync());

      failure!.Message.Must().Contain("the value 2");
      var rows = await StoredJsonInIdOrderAsync();
      rows[BatchSize - 1].Must().Contain("\"MessageId\"");
      rows[BatchSize].Must().Be(original);
   }

   TheSpecificationsStore StoreAFullBatch()
   {
      var store = ABuildOfVersion0().RootResolver.Resolve<TheSpecificationsStore>();
      store.StoreCopies(firstId: 1 - BatchSize, count: BatchSize, _first);
      return store;
   }

   static IReadOnlyList<(int? After, int Size)> BatchReadsOf(IDependencyInjectionContainer build) =>
      build.RootResolver.Resolve<IComponentSet<ISerializedDataStoreMigrator>>().OfType<TheSpecificationsStoresMigrator>().Single().BatchReads;
}
