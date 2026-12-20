using System.Data.Common;

namespace Compze.Sql.Specifications.TestInfrastructure;

static class DbCommandParameters
{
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
