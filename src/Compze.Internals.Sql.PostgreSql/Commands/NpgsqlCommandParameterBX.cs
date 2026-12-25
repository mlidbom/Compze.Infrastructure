using System.Data;
using Compze.SystemBX;
using Npgsql;
using NpgsqlTypes;

namespace Compze.Internals.Sql.PostgreSql.Commands;

public static class NpgsqlCommandParameterBX
{
   extension(NpgsqlCommand @this)
   {
      public NpgsqlCommand AddParameter(string name, int value) => @this.AddParameter(name, NpgsqlDbType.Integer, value);
      public NpgsqlCommand AddParameter(string name, long value) => @this.AddParameter(name, NpgsqlDbType.Bigint, value);
      public NpgsqlCommand AddParameter(string name, Guid value) => @this.AddParameter(name, NpgsqlDbType.Uuid, value);

      public NpgsqlCommand AddTimestampWithTimeZone(string name, DateTime value)
      {
         //todo:review: Review time zone management in all sql layers, in all code using the sql layers, and in Serialization.
         // We must have a well thought out approach for ensuring that all of this behaves sanely and consistently.
         // Start by writing tests exploring how the sql layers and the serializer deals with DateTime instances with all three different kinds when serialized/persisted with one timezone and then read/deserialized in another.
         // How are they converted? Do you get the same Kind back? Does the value change?
         //todo:review: Do we also need a ToLocalTime counterpart of Compze.SystemBX's DateTimeBX.ToUniversalTimeRequiringKind?
         return @this.AddParameter(name, NpgsqlDbType.TimestampTz, value.ToUniversalTimeRequiringKind());
      }

      public NpgsqlCommand AddVarcharParameter(string name, int length, string value) => @this.AddParameter(name, NpgsqlDbType.Varchar, value, length);
      public NpgsqlCommand AddMediumTextParameter(string name, string value) => @this.AddParameter(name, NpgsqlDbType.Text, value, -1);

      NpgsqlCommand AddParameter(NpgsqlParameter parameter)
      {
         @this.Parameters.Add(parameter);
         return @this;
      }

      NpgsqlCommand AddParameter(string name, NpgsqlDbType type, object value, int length) => @this.AddParameter(new NpgsqlParameter(name, type, length) {Value = value});

      public NpgsqlCommand AddParameter(string name, NpgsqlDbType type, object value) => @this.AddParameter(new NpgsqlParameter(name, type) {Value = value});

      public NpgsqlCommand AddNullableParameter(string name, NpgsqlDbType type, object? value) => @this.AddParameter(Nullable(new NpgsqlParameter(name, type) {Value = value}));
   }

   static NpgsqlParameter Nullable(NpgsqlParameter @this)
   {
      @this.IsNullable = true;
      @this.Direction = ParameterDirection.Input;
      @this.Value ??= DBNull.Value;
      return @this;
   }
}
