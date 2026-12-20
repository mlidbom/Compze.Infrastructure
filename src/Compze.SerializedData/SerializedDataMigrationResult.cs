namespace Compze.SerializedData;

///<summary>What <see cref="ISerializedDataMigrator.MigrateAsync"/> did: the versions it migrated the database from and to, and how many<br/>
/// values it rewrote.</summary>
public sealed class SerializedDataMigrationResult
{
   ///<summary>The migration rewrote <paramref name="rewrittenValueCount"/> values while upgrading the database from<br/>
   /// <paramref name="sourceVersions"/> to <paramref name="targetVersions"/>.</summary>
   public SerializedDataMigrationResult(SerializedDataVersions sourceVersions, SerializedDataVersions targetVersions, long rewrittenValueCount)
   {
      SourceVersions = sourceVersions;
      TargetVersions = targetVersions;
      RewrittenValueCount = rewrittenValueCount;
   }

   ///<summary>The versions the database was at before the migration.</summary>
   public SerializedDataVersions SourceVersions { get; }

   ///<summary>The versions the database is at after the migration: those the build declares.</summary>
   public SerializedDataVersions TargetVersions { get; }

   ///<summary>The number of stored values that the migration rewrote: 0 when the database was already at <see cref="TargetVersions"/>.</summary>
   public long RewrittenValueCount { get; }
}
