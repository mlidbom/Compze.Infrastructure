using System.ComponentModel.DataAnnotations;
using JetBrains.Annotations;

namespace Compze.Serialization.Testing.Specifications.TheConsumersDomain;

///<summary>What the vet found: a class that inherits members from one of another assembly, <see cref="ValidationResult"/>, whose<br/>
/// <see cref="ValidationResult.ErrorMessage"/> the consumer never sets.</summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)] //Its members are read and written by Compze's serializer.
sealed class VetsFinding(string? diagnosis) : ValidationResult(errorMessage: null)
{
   public string? Diagnosis { get; private set; } = diagnosis;
}
