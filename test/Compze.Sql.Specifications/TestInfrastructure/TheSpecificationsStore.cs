using System.Diagnostics;
using Compze.Internals.Serialization;
using Compze.Internals.Sql.Common.Commands;
using Compze.Internals.Sql.Common.ProcessLocks;
using Compze.SerializedData;
using Compze.Threading;
using Compze.TypeIdentifiers;

namespace Compze.Sql.Specifications.TestInfrastructure;

///<summary>A store of the specifications' own in a container's domain database: values of the container's mapped types, each stored as<br/>
/// JSON in a row of the table <see cref="TableName"/>, under an id of the specification's choosing. Its users hold the lock<br/>
/// <see cref="LockName"/> while they use it, as an endpoint holds its process lock: see <see cref="HoldItsLock"/>.</summary>
sealed class TheSpecificationsStore
{
   internal const string TableName = "StoredValue";
   internal const string LockName = "The specifications' store";

   readonly DomainDatabaseConnections _database;
   readonly ITypeMap _typeMap;
   readonly IDatabaseProcessLocks _processLocks;
   readonly ICompzeSerializer _serializer;

   ///<summary>Stores values at <paramref name="writesAt"/> to reproduce an earlier build, or at the build's declared versions when null.</summary>
   internal TheSpecificationsStore(DomainDatabaseConnections database, ITypeMap typeMap, IDatabaseProcessLocks processLocks, SerializedDataVersions? writesAt)
   {
      _database = database;
      _typeMap = typeMap;
      _processLocks = processLocks;
      _serializer = writesAt is {} versions ? ICompzeSerializer.At(versions, typeMap) : ICompzeSerializer.For(typeMap);
   }

   ///<summary>The statements that create the store's table, for <paramref name="sqlLayer"/>.</summary>
   internal static string SchemaCreationSql(SqlLayer sqlLayer) => sqlLayer switch
   {
      SqlLayer.MsSql => $"IF NOT EXISTS(SELECT NAME FROM sys.tables WHERE name = '{TableName}') CREATE TABLE {TableName} (Id int NOT NULL PRIMARY KEY, TypeId nvarchar(200) NOT NULL, Json nvarchar(max) NOT NULL);",
      SqlLayer.MySql => $"CREATE TABLE IF NOT EXISTS {TableName} (Id INT NOT NULL, TypeId VARCHAR(200) NOT NULL, Json LONGTEXT NOT NULL, PRIMARY KEY (Id)) ENGINE = InnoDB DEFAULT CHARACTER SET = utf8mb4;",
      SqlLayer.PgSql => $"CREATE TABLE IF NOT EXISTS {TableName} (Id INT NOT NULL PRIMARY KEY, TypeId VARCHAR(200) NOT NULL, Json TEXT NOT NULL)",
      _              => throw new UnreachableException($"{sqlLayer} is not a {nameof(SqlLayer)}.")
   };

   ///<summary>Stores <paramref name="value"/> under <paramref name="id"/>.</summary>
   internal void Store(int id, object value) => StoreJson(id, _typeMap.GetId(value.GetType()).CanonicalString, _serializer.Serialize(value, value.GetType()));

   ///<summary>Stores <paramref name="count"/> copies of <paramref name="value"/> under consecutive ids in one statement.</summary>
   internal void StoreCopies(int firstId, int count, object value)
   {
      _database.EnsureSchemaInitialized();
      var rows = string.Join(", ", Enumerable.Range(firstId, count).Select(id => $"({id}, @TypeId, @Json)"));
      _database.UseConnection(connection => connection.UseCommand(command => command.SetCommandText($"INSERT INTO {TableName} (Id, TypeId, Json) VALUES {rows}")
                                                                                    .WithParameter("TypeId", _typeMap.GetId(value.GetType()).CanonicalString)
                                                                                    .WithParameter("Json", _serializer.Serialize(value, value.GetType()))
                                                                                    .ExecuteNonQuery()));
   }

   ///<summary>Stores <paramref name="json"/> under <paramref name="id"/>, as a value of the type whose id is <paramref name="typeId"/>: as an<br/>
   /// earlier build stored it.</summary>
   internal void StoreJson(int id, string typeId, string json)
   {
      _database.EnsureSchemaInitialized();
      _database.UseConnection(connection => connection.UseCommand(command => command.SetCommandText($"INSERT INTO {TableName} (Id, TypeId, Json) VALUES (@Id, @TypeId, @Json)")
                                                                                    .WithParameter("Id", id)
                                                                                    .WithParameter("TypeId", typeId)
                                                                                    .WithParameter("Json", json)
                                                                                    .ExecuteNonQuery()));
   }

   ///<summary>The value stored under <paramref name="id"/>.</summary>
   internal TValue Read<TValue>(int id) => ICompzeSerializer.For(_typeMap).Deserialize<TValue>(JsonOf(id));

   ///<summary>The JSON stored under <paramref name="id"/>.</summary>
   internal string JsonOf(int id)
   {
      _database.EnsureSchemaInitialized();
      return _database.UseConnection(connection => connection.ReadRows(command => command.SetCommandText($"SELECT Json FROM {TableName} WHERE Id = @Id").WithParameter("Id", id),
                                                                       reader => reader.GetString(0)))
                      .Single();
   }

   ///<summary>The ids the store has values under: a use of the store that stores nothing.</summary>
   internal IReadOnlyList<int> Ids()
   {
      _database.EnsureSchemaInitialized();
      return _database.UseConnection(connection => connection.ReadRows(command => command.SetCommandText($"SELECT Id FROM {TableName}"), reader => reader.GetInt32(0)));
   }

   ///<summary>Takes the store's lock, as a user of the store holds it while it uses the store, and returns the hold, whose disposal releases it.</summary>
   internal IDatabaseProcessLockHold HoldItsLock()
   {
      _database.EnsureSchemaInitialized();
      return _processLocks.TryTake(LockName, "using the specifications' store", WaitTimeout.Zero, onLostWhileHeld: _ => {}, onTaken: null)
          ?? throw new InvalidOperationException($"The lock {LockName} is held by another.");
   }
}
