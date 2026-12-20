using Compze.SerializedData;

namespace Compze.Internals.Sql.Common._internal.SerializedData;

///<summary>The tables in which a domain database records its serialized data: the version of each assembly's data, as<br/>
/// <see cref="SerializedDataVersionAttribute"/> numbers it, and the mark that a migration of the data is under way.</summary>
static class SerializedDataRecordSchemaStrings
{
   ///<summary>The table with a row for each assembly whose serialized data in the database is at a version above 0: an assembly with no<br/>
   /// row is at version 0.</summary>
   internal static class Versions
   {
      internal const string TableName = "SerializedDataVersion";
      internal const string AssemblyName = nameof(AssemblyName);
      internal const string Version = nameof(Version);

      ///<summary>The longest assembly name the table holds.</summary>
      internal const int AssemblyNameLength = 400;
   }

   ///<summary>The table with a row while a migration of the database's serialized data is under way, or after one failed: the mark that<br/>
   /// makes every container refuse the database.</summary>
   internal static class MigrationUnderWay
   {
      internal const string TableName = "SerializedDataMigrationUnderWay";

      ///<summary>The key of the table's one row: always <see cref="TheMarksId"/>, so that the database holds at most one mark.</summary>
      internal const string Id = nameof(Id);

      ///<summary>The <see cref="Id"/> of the mark.</summary>
      internal const int TheMarksId = 1;

      ///<summary>Which process migrates, on which machine, and since when.</summary>
      internal const string Migrator = nameof(Migrator);

      ///<summary>The longest description of a migrator the table holds.</summary>
      internal const int MigratorLength = 1000;
   }
}
