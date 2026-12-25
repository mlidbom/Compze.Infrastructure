using System.Data;
using MySqlConnector;

namespace Compze.Internals.Sql.MySql.Commands;

public static class MySqlCommandParameterBX
{
   extension(MySqlCommand @this)
   {
      public MySqlCommand AddParameter(string name, int value) => @this.AddParameter(name, MySqlDbType.Int32, value);
      public MySqlCommand AddParameter(string name, long value) => @this.AddParameter(name, MySqlDbType.Int64, value);
      public MySqlCommand AddParameter(string name, Guid value) => @this.AddParameter(name, MySqlDbType.Guid, value);
      public MySqlCommand AddDateTime2Parameter(string name, DateTime value) => @this.AddParameter(name, MySqlDbType.DateTime, value);
      public MySqlCommand AddVarcharParameter(string name, int length, string value) => @this.AddParameter(name, MySqlDbType.VarString, value, length);
      public MySqlCommand AddMediumTextParameter(string name, string value) => @this.AddParameter(name, MySqlDbType.MediumText, value, -1);

      MySqlCommand AddParameter(MySqlParameter parameter)
      {
         @this.Parameters.Add(parameter);
         return @this;
      }

      MySqlCommand AddParameter(string name, MySqlDbType type, object value, int length) => @this.AddParameter(new MySqlParameter(name, type, length) {Value = value});

      public MySqlCommand AddParameter(string name, MySqlDbType type, object value) => @this.AddParameter(new MySqlParameter(name, type) {Value = value});

      public MySqlCommand AddNullableParameter(string name, MySqlDbType type, object? value) => @this.AddParameter(Nullable(new MySqlParameter(name, type) {Value = value}));
   }

   static MySqlParameter Nullable(MySqlParameter @this)
   {
      @this.IsNullable = true;
      @this.Direction = ParameterDirection.Input;
      @this.Value ??= DBNull.Value;
      return @this;
   }
}
