using System.Data;
using Microsoft.Data.SqlClient;

namespace Compze.Internals.Sql.MicrosoftSql.Commands;

public static class SqlCommandParameterBX
{
   extension(SqlCommand @this)
   {
      public SqlCommand AddParameter(string name, int value) => @this.AddParameter(name, SqlDbType.Int, value);
      public SqlCommand AddParameter(string name, long value) => @this.AddParameter(name, SqlDbType.BigInt, value);
      public SqlCommand AddParameter(string name, Guid value) => @this.AddParameter(name, SqlDbType.UniqueIdentifier, value);
      public SqlCommand AddDateTime2Parameter(string name, DateTime value) => @this.AddParameter(name, SqlDbType.DateTime2, value);
      public SqlCommand AddNVarcharParameter(string name, int length, string value) => @this.AddParameter(name, SqlDbType.NVarChar, value, length);
      public SqlCommand AddNVarcharMaxParameter(string name, string value) => @this.AddParameter(name, SqlDbType.NVarChar, value, -1);

      SqlCommand AddParameter(SqlParameter parameter)
      {
         @this.Parameters.Add(parameter);
         return @this;
      }

      SqlCommand AddParameter(string name, SqlDbType type, object value, int length) => @this.AddParameter(new SqlParameter(name, type, length) {Value = value});

      public SqlCommand AddParameter(string name, SqlDbType type, object value) => @this.AddParameter(new SqlParameter(name, type) {Value = value});

      public SqlCommand AddNullableParameter(string name, SqlDbType type, object? value) => @this.AddParameter(Nullable(new SqlParameter(name, type) {Value = value}));
   }

   static SqlParameter Nullable(SqlParameter @this)
   {
      @this.IsNullable = true;
      @this.Direction = ParameterDirection.Input;
      @this.Value ??= DBNull.Value;
      return @this;
   }
}
