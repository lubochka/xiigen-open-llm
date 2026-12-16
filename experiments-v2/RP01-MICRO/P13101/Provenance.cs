using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using TranslationDomain;

namespace P131;

public sealed record SourceProof(string Head, string[] LocalDelta, Dictionary<string, string> Inputs,
    Dictionary<string, string> Assemblies, string HostAssemblySha256, string NativeAssemblySha256,
    string ClosureIdentity, string Serializer, string Model, string Reasoning, string Worker,
    string ModelEvidence, string[] PdbDocuments);

public static class Provenance
{
    public static string ReadHead(string repo)
    {
        string git = Path.Combine(repo, ".git");
        string head = File.ReadAllText(Path.Combine(git, "HEAD")).Trim();
        if (!head.StartsWith("ref: ", StringComparison.Ordinal)) return head;
        string reference = head[5..];
        string loose = Path.Combine(git, reference);
        if (File.Exists(loose)) return File.ReadAllText(loose).Trim();
        return File.ReadLines(Path.Combine(git, "packed-refs")).Single(x => x.EndsWith(" " + reference, StringComparison.Ordinal)).Split(' ')[0];
    }

    public static SourceProof Freeze(string hostRoot, string repo, string attempt)
    {
        Contract.Require(ReadHead(repo) == Contract.Head, "SOURCE_HEAD");
        var inputs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var buildRoot = Path.Combine(attempt, "build-inputs");
        var inputFiles = Directory.GetFiles(buildRoot, "*.inputs.txt");
        Contract.Require(inputFiles.Length >= 2, "BUILD_INPUTS_MISSING");
        foreach (var list in inputFiles)
            foreach (var row in File.ReadAllLines(list).Where(x => !string.IsNullOrWhiteSpace(x)))
            {
                int split = row.LastIndexOf('|');
                Contract.Require(split > 0, "BUILD_INPUT_FORMAT");
                string path = row[..split].TrimStart('\uFEFF');
                string hash = row[(split + 1)..].ToLowerInvariant();
                Contract.Require(Contract.FileHash(path) == hash, "COMPILE_INPUT_CHANGED: " + path);
                if (inputs.TryGetValue(path, out var prior)) Contract.Require(prior == hash, "INCONSISTENT_COMPILE_INPUT");
                inputs[path] = hash;
            }
        foreach (var file in Directory.EnumerateFiles(hostRoot, "*", SearchOption.AllDirectories))
        {
            string relative = Path.GetRelativePath(hostRoot, file).Replace('\\', '/');
            if (relative == "PRIMARY.claim" || relative.Split('/').Any(x => x is "bin" or "obj" or "results" or "starts" or "qa-results")) continue;
            inputs[file] = Contract.FileHash(file);
        }
        var assemblies = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string bin = Path.GetDirectoryName(typeof(Program).Assembly.Location)!;
        foreach (var file in Directory.GetFiles(bin).Where(x => Path.GetExtension(x) is ".dll" or ".pdb" || x.EndsWith(".deps.json") || x.EndsWith(".runtimeconfig.json")))
            assemblies[file] = Contract.FileHash(file);

        // Every project compiled by this build must have its matching portable PDB in the output closure.
        var documents = new List<string>();
        foreach (var properties in Directory.GetFiles(buildRoot, "*.properties.txt"))
        {
            var lines = File.ReadAllLines(properties).Where(x => x.Contains('=')).ToArray();
            string assemblyName = lines.Single(x => x.StartsWith("AssemblyName=", StringComparison.Ordinal))[13..];
            Contract.Require(lines.Contains("Configuration=Release"), "NON_RELEASE_PROJECT");
            string dll = Path.Combine(bin, assemblyName + ".dll");
            string pdb = Path.Combine(bin, assemblyName + ".pdb");
            Contract.Require(File.Exists(dll) && File.Exists(pdb), "MISSING_CLOSURE_DLL_PDB: " + assemblyName);
            documents.AddRange(VerifyPdb(dll, pdb, inputs));
        }
        Contract.Require(documents.Any(x => x.Contains("27.TranslationDomain/TranslationMachine.cs", StringComparison.OrdinalIgnoreCase)), "NATIVE_SOURCE_NOT_IN_PDB");
        string closure = Contract.Hash(System.Text.Encoding.UTF8.GetBytes(StateComparer.Canonical(
            System.Text.Json.JsonSerializer.SerializeToNode(new { inputs, assemblies }, Contract.Json))));
        string[] delta = File.ReadAllLines(Path.Combine(attempt, "process", "git-status", "stdout.txt"));
        Contract.Require(delta.All(x => x.Length == 0 || x.Replace('\\', '/').Contains("experiments-v2/RP01-MICRO/P13101/", StringComparison.Ordinal)), "OUT_OF_SCOPE_LOCAL_DELTA");
        return new SourceProof(Contract.Head, delta, inputs, assemblies, Contract.FileHash(typeof(Program).Assembly.Location),
            Contract.FileHash(typeof(TranslationMachine).Assembly.Location), closure,
            "TranslationCheckpointJsonOptions.Standard/schema1/exact-key2", "gpt-6-astra", "xhigh", "/root/experiment_131",
            "explicit work order; runtime model identity unavailable", documents.ToArray());
    }

    public static void Verify(SourceProof proof, string repo)
    {
        Contract.Require(proof.Head == Contract.Head && ReadHead(repo) == proof.Head, "SOURCE_HEAD_CHANGED");
        foreach (var file in proof.Inputs.Concat(proof.Assemblies))
            Contract.Require(Contract.FileHash(file.Key) == file.Value, "FROZEN_BYTES_CHANGED: " + file.Key);
        Contract.Require(proof.HostAssemblySha256 == Contract.FileHash(typeof(Program).Assembly.Location)
            && proof.NativeAssemblySha256 == Contract.FileHash(typeof(TranslationMachine).Assembly.Location), "LOADED_ASSEMBLY_CHANGED");
    }
    private static string[] VerifyPdb(string dll, string pdb, Dictionary<string, string> inputs)
    {
        using var binary = new PEReader(File.OpenRead(dll));
        using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var reader = provider.GetMetadataReader();
        var id = new BlobContentId(reader.DebugMetadataHeader!.Id);
        Contract.Require(binary.ReadDebugDirectory().Where(x => x.Type == DebugDirectoryEntryType.CodeView)
            .Any(x => binary.ReadCodeViewDebugDirectoryData(x).Guid == id.Guid && x.Stamp == id.Stamp), "DLL_PDB_IDENTITY");
        var documents = new List<string>();
        foreach (var handle in reader.Documents)
        {
            var document = reader.GetDocument(handle);
            string path = reader.GetString(document.Name);
            byte[] expected = reader.GetBlobBytes(document.Hash);
            var algorithm = reader.GetGuid(document.HashAlgorithm);
            if (!File.Exists(path))
            {
                // Source generators embed text in portable PDBs and do not necessarily write a disk file.
                // Such a document is accepted only with its embedded-source record, never a missing ordinary source.
                var embedded = reader.GetCustomDebugInformation(handle).Select(reader.GetCustomDebugInformation)
                    .Any(x => reader.GetGuid(x.Kind) == new Guid("0e8a571b-6926-466e-b4ad-8ab04611f5fe"));
                Contract.Require(embedded, "PDB_SOURCE_ABSENT: " + path);
                documents.Add("EMBEDDED_GENERATED:" + path.Replace('\\', '/'));
                continue;
            }
            byte[] bytes = File.ReadAllBytes(path);
            byte[] actual = algorithm == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") ? SHA256.HashData(bytes)
                : algorithm == new Guid("ff1816ec-aa5e-4d10-87f7-6f4963833460") ? SHA1.HashData(bytes) : [];
            Contract.Require(actual.Length > 0 && actual.SequenceEqual(expected), "PDB_SOURCE_CHECKSUM: " + path);
            Contract.Require(inputs.ContainsKey(path), "PDB_SOURCE_NOT_IN_COMPILE_INPUTS: " + path);
            documents.Add(path.Replace('\\', '/'));
        }
        return documents.ToArray();
    }
}
