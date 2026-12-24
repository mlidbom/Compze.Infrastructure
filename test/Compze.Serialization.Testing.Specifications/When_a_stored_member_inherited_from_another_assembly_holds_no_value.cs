using Compze.Serialization.Testing.Specifications.TheConsumersDomain;

namespace Compze.Serialization.Testing.Specifications;

///<summary>The consumer lists a <see cref="VetsFinding"/>, which inherits members that hold no value from an assembly it doesn't declare, as a<br/>
/// tevent inherits what only publishing it sets.</summary>
public class When_a_stored_member_inherited_from_another_assembly_holds_no_value : Given_a_consumers_serialization_samples
{
   string GetFailureListing(VetsFinding finding) => GetFailureMessage(() => CreateSamples(requireSampleOf: _ => false).Sample(finding, storedAs: "finding").AssertEachReadsBack());

   [XF] public void the_check_requires_no_value_in_it() => GetFailureListing(new VetsFinding("a thorn")).Must().Contain("Stored new").NotContain("Members no sample holds a value in");

   [XF] public void the_check_requires_a_value_in_a_member_the_class_declares_itself() => GetFailureListing(new VetsFinding(diagnosis: null)).Must().Contain("VetsFinding.Diagnosis: at Diagnosis");
}
