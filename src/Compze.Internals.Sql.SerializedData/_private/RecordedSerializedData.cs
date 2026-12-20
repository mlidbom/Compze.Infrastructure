using Compze.SerializedData;

namespace Compze.Internals.Sql.SerializedData._private;

///<summary>What a domain database records of its serialized data, as read at one moment: the version of each assembly's data, and who<br/>
/// migrates it, if a migration is under way or failed.</summary>
sealed class RecordedSerializedData
{
   internal RecordedSerializedData(SerializedDataVersions versions, string? migrationUnderWayBy)
   {
      Versions = versions;
      MigrationUnderWayBy = migrationUnderWayBy;
   }

   ///<summary>The recorded version of each assembly: an assembly with none recorded is at 0.</summary>
   internal SerializedDataVersions Versions { get; }

   ///<summary>Which process marked the database as being migrated, on which machine, and since when: null when no migration is under way.</summary>
   string? MigrationUnderWayBy { get; }

   ///<summary>Throws, saying to restore the backup, when a migration marked the database and did not complete.</summary>
   internal void AssertNoMigrationIsUnderWay()
   {
      if(MigrationUnderWayBy is {} migrator)
         throw new InvalidOperationException(
            $"The domain database is marked as being migrated, by {migrator}: that migration of its serialized data did not complete, and left the database partly migrated. " +
            "Restore the backup taken before the migration, correct what the migration's failure said, and run the migration again.");
   }

   ///<summary>The versions the database is at, compared with those <paramref name="build"/> declares.</summary>
   internal DatabaseVersions ComparedWith(SerializedDataOfTheBuild build) => new(Versions, build);
}
