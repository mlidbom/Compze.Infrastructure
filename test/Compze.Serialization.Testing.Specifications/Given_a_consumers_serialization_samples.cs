using System.Text.Json;
using System.Text.Json.Nodes;
using Compze.Abstractions;
using Compze.Serialization.Testing.Specifications.TheConsumersDomain;

namespace Compze.Serialization.Testing.Specifications;

///<summary>A consumer's serialization samples, in a folder of their own, of a value of each class that the consumer stores: a <see cref="Cat"/>, as<br/>
/// its snapshot, and the chores to do for the cat.</summary>
public class Given_a_consumers_serialization_samples : IDisposable
{
   private protected static readonly EntityId Tom = new(Guid.Parse("6b0c1d39-31cf-4d6f-9b5e-2c8a51c7e0a4"));

   ///<summary>The folder the samples are stored in.</summary>
   protected DirectoryInfo SamplesFolder { get; } = Directory.CreateTempSubdirectory("Compze.Serialization.Testing.Specifications.");

   ///<summary>The samples in the folder, of the types of the consumer's domain, which require a sample of each cat and chore, or of what<br/>
   /// <paramref name="requireSampleOf"/> says.</summary>
   private protected ISerializationSamples CreateSamples(Func<Type, bool>? requireSampleOf = null) =>
      ISerializationSamples.FromFolder(SamplesFolder.FullName, types => types.MapTypesFromAssemblyContaining<FeedTheCat>(), requireSampleOf ?? IsStored);

   ///<summary>Whether the consumer stores instances of <paramref name="type"/>.</summary>
   private protected static bool IsStored(Type type) => type == typeof(Cat) || type.IsAssignableTo(typeof(IChore));

   ///<summary>A snapshot of Tom, with a value in every member.</summary>
   private protected static CatSnapshot TomsSnapshot { get; } = new(Tom, "Tom", nickname: "Tommy", collar: "red", toys: [new Toy("ball", squeak: "eek")], favourite: new Toy("mouse", squeak: "squeak"), livesLeft: 9);

   ///<summary>Tom fed fish, with a value in every member.</summary>
   private protected static FeedTheCat FeedingTomFish { get; } = new(Tom, "fish");

   ///<summary>The consumer's specification: lists a value of each class it stores, <paramref name="cat"/>, or by default<br/>
   /// <see cref="TomsSnapshot"/>, stored as a <see cref="Cat"/>, and <paramref name="feeding"/>, or by default <see cref="FeedingTomFish"/>, with what<br/>
   /// <paramref name="listMore"/> lists, and checks the samples.</summary>
   private protected void CheckSamples(Func<ISerializationSamples, ISerializationSamples>? listMore = null, CatSnapshot? cat = null, FeedTheCat? feeding = null) =>
      (listMore ?? (it => it))(CreateSamples().Sample(cat ?? TomsSnapshot, storedAs: typeof(Cat))
                                              .Sample(feeding ?? FeedingTomFish)
                                              .Sample(new TakeTheCatToTheVet(Tom, "a sore paw")))
        .AssertEachReadsBack();

   ///<summary>What the check fails with.</summary>
   private protected string GetCheckFailureMessage(Func<ISerializationSamples, ISerializationSamples>? listMore = null, CatSnapshot? cat = null, FeedTheCat? feeding = null) =>
      GetFailureMessage(() => CheckSamples(listMore, cat, feeding));

   ///<summary>What <paramref name="action"/> fails with.</summary>
   private protected static string GetFailureMessage(Action action) => Invoking(action).Must().Throw<Exception>().Which.Message;

   ///<summary>Each sample's file, without the hash of its shape: <c>FeedTheCat</c>.</summary>
   protected IReadOnlyList<string> GetStoredSampleNames() =>
      [..SamplesFolder.EnumerateFiles("*.json", SearchOption.AllDirectories)
                .Select(it => Path.GetFileNameWithoutExtension(Path.GetFileNameWithoutExtension(it.Name)))
                .Order(StringComparer.Ordinal)];

   ///<summary>The content of the one sample stored as <paramref name="sample"/>, named as <see cref="GetStoredSampleNames"/> names it.</summary>
   protected JsonObject ReadSample(string sample) => JsonNode.Parse(File.ReadAllText(GetSampleFile(sample).FullName))!.AsObject();

   ///<summary>Changes the sample stored as <paramref name="sample"/>, as an earlier build would have written it otherwise.</summary>
   protected void UpdateSample(string sample, Action<JsonObject> change)
   {
      var content = ReadSample(sample);
      change(content);
      File.WriteAllText(GetSampleFile(sample).FullName, content.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
   }

   ///<summary>Renames the <paramref name="member"/> that <paramref name="holder"/>, a part of a sample, holds.</summary>
   protected static void RenameMember(JsonObject holder, string member, string renamed)
   {
      var value = holder[member]!.DeepClone();
      holder.Remove(member);
      holder[renamed] = value;
   }

   FileInfo GetSampleFile(string sample) =>
      SamplesFolder.EnumerateFiles("*.json", SearchOption.AllDirectories).Single(it => it.Name.StartsWith($"{sample}.", StringComparison.Ordinal));

   public void Dispose()
   {
      SamplesFolder.Delete(recursive: true);
      GC.SuppressFinalize(this);
   }
}
