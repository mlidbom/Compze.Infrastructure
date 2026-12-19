using System.Reflection;
using System.Reflection.Emit;

namespace Compze.Infrastructure.Tests.CodePolicies.Infrastructure;

static partial class MethodBaseBX
{
   ///<summary>Decodes the instructions of a method body's IL, as ECMA-335 partition III lays them out: an opcode of one byte, or of two<br/>
   /// whose first is <c>0xFE</c>, followed by an operand whose size the opcode's <see cref="OperandType"/> gives.</summary>
   static class IL
   {
      const byte FirstByteOfATwoByteOpCode = 0xFE;

      static readonly IReadOnlyDictionary<ushort, OpCode> OpCodesByValue =
         typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
                        .Select(field => (OpCode)field.GetValue(null)!)
                        .ToDictionary(opCode => unchecked((ushort)opCode.Value));

      public static OpCode OpCodeAt(byte[] il, int position) =>
         il[position] == FirstByteOfATwoByteOpCode
            ? OpCodesByValue[(ushort)((FirstByteOfATwoByteOpCode << 8) | il[position + 1])]
            : OpCodesByValue[il[position]];

      public static int OperandSizeOf(OpCode opCode, byte[] il, int operandPosition) => opCode.OperandType switch
      {
         OperandType.InlineNone => 0,
         OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
         OperandType.InlineVar => 2,
         OperandType.InlineBrTarget or OperandType.InlineField or OperandType.InlineI or OperandType.InlineMethod or OperandType.InlineSig
            or OperandType.InlineString or OperandType.InlineTok or OperandType.InlineType or OperandType.ShortInlineR => 4,
         OperandType.InlineI8 or OperandType.InlineR => 8,
         OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(il, operandPosition), // the number of branch targets, then each target
         _ => throw new ArgumentOutOfRangeException(nameof(opCode), opCode.OperandType, $"{opCode.Name} has an operand type ECMA-335 doesn't define for a method body.")
      };
   }
}
