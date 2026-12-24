using System.Text;
using Compze.Internals.Serialization._internal;

namespace Compze.Serialization.Testing._private;

///<summary>What a check of the samples found that isn't as it should be, reported in one <see cref="SerializationSamplesException"/>.</summary>
sealed class Findings(DirectoryInfo folder)
{
   const string MemberChangeGuidance =
      "In what a domain database stores, a member renamed is declared on its property with [RenamedFrom(\"…\", version: n)], and one removed on "
    + "purpose on its type with [RemovedMember(\"…\", version: n)], where n is the version its assembly's serialized data is raised to for the "
    + "change: raise the assembly's [assembly: SerializedDataVersion(n)], and run the migration of the application's domain database as the build "
    + "is deployed. In what no migration rewrites, such as JSON files, a renamed member retains its stored name with [JsonPropertyName(\"…\")] on "
    + "its property, and a member removed on purpose is named on its type with [RemovedMembers(\"…\")]: both hold at every version. "
    + "Delete a sample only when nothing stored as it holds needs to be read any longer: for what a domain database stores, the check says when.";

   readonly DirectoryInfo _folder = folder;
   readonly List<string> _notRead = [];
   readonly List<string> _unsupportedVersions = [];
   readonly List<string> _lost = [];
   readonly List<string> _notListed = [];
   readonly List<string> _missingSampleValues = [];
   readonly List<string> _newlyStored = [];

   internal void ReportUnknownType(Sample sample) =>
      _notRead.Add(StoredIdentity.IsTypeId(sample.StoredAs)
                      ? $"{sample}: its type id {sample.StoredAs} maps to no type. Declare the assembly that maps it where the samples are created. A type's id stays the same when it is renamed; a type retired is read as another with ReadRetiredTypeAs."
                      : $"{sample}: no value is listed stored as {sample.StoredAs}. List one, or delete the samples if the class is no longer stored.");

   internal void ReportReadFailure(Sample sample, Exception exception) => _notRead.Add($"{sample}: {exception.GetType().Name}: {exception.Message}");

   internal void ReportUnsupportedVersion(Sample sample, string reason) => _unsupportedVersions.Add($"{sample}: {reason}");

   internal void ReportLoss(Sample sample, string loss) => _lost.Add($"{sample}: {loss}");

   internal void ReportUnlistedClass(Type @class) => _notListed.Add(@class.FullName!);

   internal void ReportMissingSampleValue(StoredMember member, ListedValue listed) => _missingSampleValues.Add($"{member.FullName}: at {member.Path} of {listed}");

   internal void ReportNewSample(Sample sample) => _newlyStored.Add(sample.ToString());

   internal void AssertNoFindings()
   {
      if(_notRead.Count + _unsupportedVersions.Count + _lost.Count + _notListed.Count + _missingSampleValues.Count + _newlyStored.Count == 0) return;

      var message = new StringBuilder($"The serialization samples in {_folder.FullName}:");
      AppendSection(message, "Don't read back:", _notRead);
      AppendSection(message, "Stored at serialized data versions this build doesn't read:", _unsupportedVersions);
      AppendSection(message, "Lost when read back and written again:", _lost);
      AppendSection(message, "Stored classes, with no value listed, so that nothing guards what is stored of them:", _notListed);
      AppendSection(message, "Members no sample holds a value in, so that nothing guards them. Give each a value in a value you list:", _missingSampleValues);
      AppendSection(message, "Stored new, as no sample had the shape of a value listed. Commit them with the change that made them:", _newlyStored);
      if(_notRead.Count + _lost.Count > 0) message.Append("\n\n").Append(MemberChangeGuidance);
      throw new SerializationSamplesException(message.ToString());
   }

   static void AppendSection(StringBuilder message, string heading, List<string> lines)
   {
      if(lines.Count == 0) return;
      message.Append("\n\n").Append(heading);
      foreach(var line in lines) message.Append("\n- ").Append(line);
   }
}
