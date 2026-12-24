using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Compze.SerializedData;

namespace Compze.Serialization.Testing._private;

///<summary>A serialization sample: the JSON Compze's serializer wrote of a value, what the value is stored as, a type id or a name, and the<br/>
/// serialized data versions it was stored at.</summary>
///<remarks>Stored in a file of its own, which holds the JSON as it was written, the versions unless every assembly was at version 0, and, for<br/>
/// whoever reads the file, the .NET name its type had when it was written.</remarks>
sealed class Sample
{
   static readonly JsonSerializerOptions Readable = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

   readonly string? _path;

   Sample(string storedAs, string writtenAs, SerializedDataVersions serializedDataVersions, string json, string? path)
   {
      StoredAs = storedAs;
      WrittenAs = writtenAs;
      SerializedDataVersions = serializedDataVersions;
      Json = json;
      _path = path;
   }

   ///<summary>What the value is known as: a type id, or a name that outlives renaming the class. See <see cref="StoredIdentity"/>.</summary>
   internal string StoredAs { get; }

   ///<summary>The .NET name of the value's type when it was written: for whoever reads the file.</summary>
   internal string WrittenAs { get; }

   ///<summary>The serialized data versions the build that wrote it declared: those it was stored at. A file that records none was stored at<br/>
   /// version 0 of every assembly, as every sample was before assemblies declared versions.</summary>
   internal SerializedDataVersions SerializedDataVersions { get; }

   internal string Json { get; }

   ///<summary>What the value is stored as, and the shape of its JSON. One sample per key suffices.</summary>
   internal string CoverageKey => field ??= $"{StoredAs}\n{StoredShape.FromJson(Json)}";

   ///<summary>A sample of a value written as <paramref name="json"/> at <paramref name="serializedDataVersions"/>, not yet stored in a file.</summary>
   internal static Sample Create(string storedAs, string writtenAs, SerializedDataVersions serializedDataVersions, string json) =>
      new(storedAs, writtenAs, serializedDataVersions, json, path: null);

   ///<summary>The sample stored in <paramref name="file"/>, somewhere in <paramref name="folder"/>.</summary>
   internal static Sample Load(FileInfo file, DirectoryInfo folder)
   {
      using var content = JsonDocument.Parse(File.ReadAllText(file.FullName));
      var root = content.RootElement;
      return new Sample(root.GetProperty(nameof(StoredAs)).GetString()!,
                        root.GetProperty(nameof(WrittenAs)).GetString()!,
                        ReadSerializedDataVersions(root),
                        root.GetProperty("Stored").GetRawText(),
                        Path.GetRelativePath(folder.FullName, file.FullName).Replace('\\', '/'));

      static SerializedDataVersions ReadSerializedDataVersions(JsonElement root) =>
         root.TryGetProperty(nameof(SerializedDataVersions), out var versions)
            ? SerializedDataVersions.From(versions.EnumerateObject().Select(it => KeyValuePair.Create(it.Name, it.Value.GetInt32())))
            : SerializedDataVersions.Zero;
   }

   ///<summary>Stores this sample in a new file of its own in <paramref name="folder"/>, named <paramref name="name"/> and a hash of what it is stored<br/>
   /// as and its shape, so that samples added on two branches don't take one file. Returns the sample as stored.</summary>
   ///<remarks>A sample whose file was changed by hand, such as to hold what an earlier build wrote, retains its file's name, which then may be<br/>
   /// the name of a sample of another shape: that one takes the name with the next free number.</remarks>
   internal Sample StoreIn(DirectoryInfo folder, string name)
   {
      folder.Create();
      var file = FindAvailableFile($"{name}.{ComputeCoverageHash()}");
      File.WriteAllText(file.FullName, GetContent(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
      return Load(file, folder);

      FileInfo FindAvailableFile(string uniqueName) =>
         Enumerable.Range(1, int.MaxValue)
                   .Select(number => new FileInfo(Path.Combine(folder.FullName, number == 1 ? $"{uniqueName}.json" : $"{uniqueName}-{number}.json")))
                   .First(it => !it.Exists);
   }

   string ComputeCoverageHash() => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(CoverageKey)))[..8];

   string GetContent() =>
      $$"""
        {
          "{{nameof(StoredAs)}}": {{Quote(StoredAs)}},
          "{{nameof(WrittenAs)}}": {{Quote(WrittenAs)}},{{FormatSerializedDataVersions()}}
          "Stored": {{Json.ReplaceLineEndings("\n").Replace("\n", "\n  ", StringComparison.Ordinal)}}
        }

        """.ReplaceLineEndings("\n");

   ///<summary>The line of the file that records <see cref="SerializedDataVersions"/>, or nothing at version 0 of every assembly.</summary>
   string FormatSerializedDataVersions() =>
      SerializedDataVersions.ByAssemblyName.Count == 0
         ? ""
         : $"\n  \"{nameof(SerializedDataVersions)}\": {{ {string.Join(", ", SerializedDataVersions.ByAssemblyName.Select(it => $"{Quote(it.Key)}: {it.Value}"))} }},";

   static string Quote(string text) => JsonSerializer.Serialize(text, Readable);

   public override string ToString() => _path is null ? $"a {WrittenAs}" : $"{_path}, written as a {WrittenAs}";
}
