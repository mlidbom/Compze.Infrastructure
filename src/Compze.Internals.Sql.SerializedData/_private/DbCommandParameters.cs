namespace Compze.Internals.Sql.SerializedData._private;

static class DbCommandParameters
{
   //refactor: The same as DatabaseServerProcessLocks.AddParameter in Compze.Internals.Sql.Common, and as the Sql specifications'
   //   DbCommandParameters: one extension, public in Sql.Common's Commands, would serve them all.
   extension(DbCommand @this)
   {
      ///<summary>Adds a parameter named <paramref name="name"/>, which the command's SQL names <c>@<paramref name="name"/></c> on every<br/>
      /// engine, with <paramref name="value"/>, and returns the command.</summary>
      internal DbCommand WithParameter(string name, object value)
      {
         var parameter = @this.CreateParameter();
         parameter.ParameterName = name;
         parameter.Value = value;
         @this.Parameters.Add(parameter);
         return @this;
      }
   }
}
