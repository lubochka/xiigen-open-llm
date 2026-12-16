# -*- coding: utf-8 -*-
# AST-SIB-CACHE-01: preparation of the isolated micro-host.
# Creates Native/A.cs, Native/B.cs, data/*.cs, Runner.csproj, manifest.json, source-ab.diff.
# Never starts training. Refuses to overwrite existing files with different bytes.
import argparse
import difflib
import hashlib
import json
import os
import subprocess
import sys

SOURCE_SHA = "0b76ab950d82534f5904005dda096545505ae307"
SOURCE_PATH = "12.SemanticCompiler/Prediction/StructuralKnn.cs"
MAX_PATH_LEN = 240

# Exact original sibling block (lines 54-59 of the pinned file).
ORIGINAL_SIBLING_BLOCK = """        var positionInParent = (byte)0;
        var siblingCount = (byte)0;
        if (node.Parent is not null)
        {
            var siblings = node.Parent.ChildNodes().ToList();
            siblingCount = (byte)Math.Min(siblings.Count, 255);
            var index = siblings.IndexOf(node);
            positionInParent = (byte)Math.Min(index >= 0 ? index : 0, 255);
        }
"""

# The same block, served from the per-call cache. Semantics (cap 255, fallback 0) unchanged.
CACHED_SIBLING_BLOCK = """        var positionInParent = (byte)0;
        var siblingCount = (byte)0;
        if (node.Parent is not null)
        {
            var cached = cache.Get(node);
            positionInParent = cached.Position;
            siblingCount = cached.Count;
        }
"""

EXTRACT_HEADER = """    // Extract one compact vector from a Roslyn node.
    public static StructuralVector Extract(SyntaxNode node, short fileId = 0)
"""

EXTRACT_HEADER_CACHED = """    // Same extraction, but sibling position/count come from one per-training-call cache.
    internal static StructuralVector Extract(SyntaxNode node, short fileId, SiblingFeatureCache cache)
"""

NODE_TYPE_COMMENT = "    // Convert Roslyn syntax kind to the compact token id used by E09."

TRAIN_CALL_ORIGINAL = """            var vector = StructuralVectorExtractor.Extract(nodes[index], fileId);
"""
TRAIN_CALL_CACHED = """            var vector = StructuralVectorExtractor.Extract(nodes[index], fileId, cache);
"""

NODES_LINE = """        var nodes = CSharpSyntaxTree.ParseText(csharpSource).GetRoot().DescendantNodes().ToArray();
"""
NODES_LINE_WITH_CACHE = """        var nodes = CSharpSyntaxTree.ParseText(csharpSource).GetRoot().DescendantNodes().ToArray();
        var cache = new SiblingFeatureCache();
"""

CACHE_CLASS = """
// One-call sibling feature cache: lives only inside a single TrainFromSource over one syntax tree.
internal sealed class SiblingFeatureCache
{
    private readonly Dictionary<SyntaxNode, byte> _counts = new();
    private readonly Dictionary<SyntaxNode, byte> _positions = new();

    internal (byte Position, byte Count) Get(SyntaxNode node)
    {
        if (node.Parent is not { } parent) return (0, 0);
        if (!_counts.TryGetValue(parent, out var count))
        {
            var children = parent.ChildNodes().ToArray();
            count = (byte)Math.Min(children.Length, 255);
            _counts.Add(parent, count);
            for (var i = 0; i < children.Length; i++)
                _positions.TryAdd(children[i], (byte)Math.Min(i, 255));
        }
        return (_positions.TryGetValue(node, out var index) ? index : (byte)0, count);
    }
}
"""

HELDOUT = """namespace AstExam {
  public sealed class Questions {
    public int H(int x) {
      x += 2001;
      x -= 2002;
      if (x > 2003) { x += 2004; }
      return x;
    }
  }
}
"""

CSPROJ = """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net9.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <AssemblyName>AstSibCache01</AssemblyName>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.CodeAnalysis.CSharp" Version="4.12.0" />
    <Compile Include="Program.cs" />
    <Compile Include="Native/A.cs" />
    <Compile Include="Native/B.cs" />
  </ItemGroup>
</Project>
"""


def training_source(method_count, width):
    out = ['namespace AstTrain { public sealed class Lessons {']
    for m in range(method_count):
        out.append(f'public int M{m:03d}(int x) {{')
        for i in range(width):
            out.append(f'x += {m * width + i + 1};')
        out.append('return x; }')
    out.append('} }')
    return '\n'.join(out) + '\n'


def sha256_text(text):
    return hashlib.sha256(text.encode('utf-8')).hexdigest()


def write_new(path, text):
    """Write UTF-8 without BOM, LF. Refuse to overwrite different bytes."""
    data = text.encode('utf-8')
    if os.path.exists(path):
        with open(path, 'rb') as handle:
            existing = handle.read()
        if existing == data:
            return 'identical'
        raise SystemExit(f'REFUSE_OVERWRITE_DIFFERENT_BYTES: {path}')
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, 'wb') as handle:
        handle.write(data)
    return 'created'


def make_arm_a(original):
    """A is the pinned original with only the namespace renamed."""
    if 'namespace SemanticCompiler.Prediction;' not in original:
        raise SystemExit('NAMESPACE_MARKER_NOT_FOUND')
    return original.replace('namespace SemanticCompiler.Prediction;',
                            'namespace AstSibCache01.A;', 1)


def make_arm_b(original):
    """B = A plus the single factor: one scoped sibling cache used inside TrainFromSource."""
    text = original.replace('namespace SemanticCompiler.Prediction;',
                            'namespace AstSibCache01.B;', 1)

    # 1. Build the internal cached overload from the exact public method text.
    start = text.index(EXTRACT_HEADER)
    end = text.index(NODE_TYPE_COMMENT)
    public_method = text[start:end]
    if ORIGINAL_SIBLING_BLOCK not in public_method:
        raise SystemExit('SIBLING_BLOCK_NOT_FOUND')
    cached_method = public_method.replace(EXTRACT_HEADER, EXTRACT_HEADER_CACHED, 1)
    cached_method = cached_method.replace(ORIGINAL_SIBLING_BLOCK, CACHED_SIBLING_BLOCK, 1)

    # 2. Insert the overload right after the untouched public method.
    text = text[:end] + cached_method + text[end:]

    # 3. TrainFromSource creates the cache and passes it to the extractor.
    if text.count(NODES_LINE) != 1:
        raise SystemExit('NODES_LINE_NOT_UNIQUE')
    text = text.replace(NODES_LINE, NODES_LINE_WITH_CACHE, 1)
    if text.count(TRAIN_CALL_ORIGINAL) != 1:
        raise SystemExit('TRAIN_CALL_NOT_UNIQUE')
    text = text.replace(TRAIN_CALL_ORIGINAL, TRAIN_CALL_CACHED, 1)

    # 4. Append the cache implementation.
    return text.rstrip('\n') + '\n' + CACHE_CLASS


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--source-core', required=True)
    parser.add_argument('--core', required=True)
    parser.add_argument('--planning', required=True)
    parser.add_argument('--out', required=True)
    args = parser.parse_args()

    source_core = args.source_core
    host = args.core
    out = args.out

    # Preflight: roots, attempt absence, path budget, toolchain.
    if not os.path.isdir(os.path.join(source_core, '.git')):
        raise SystemExit(f'SOURCE_CORE_NOT_A_GIT_CHECKOUT: {source_core}')
    if not os.path.isdir(args.planning):
        print(f'PLANNING_DIR_MISSING (read-only reference only): {args.planning}')
    if os.path.exists(out):
        raise SystemExit('ATTEMPT_EXISTS_NO_REPLAY')

    planned = [
        os.path.join(host, 'Native', 'A.cs'),
        os.path.join(host, 'Native', 'B.cs'),
        os.path.join(host, 'data', 'train-narrow.cs'),
        os.path.join(host, 'data', 'train-wide.cs'),
        os.path.join(host, 'data', 'heldout.cs'),
        os.path.join(host, 'Runner.csproj'),
        os.path.join(out, 'manifest.json'),
        os.path.join(out, 'nA', 'state-after.json'),
        os.path.join(out, 'wB', 'predictions.json'),
    ]
    for item in planned:
        if len(os.path.abspath(item)) > MAX_PATH_LEN:
            raise SystemExit(f'PATH_TOO_LONG: {item}')

    # net9.0 needs a 9.x runtime; the active SDK may legitimately be newer.
    dotnet = subprocess.run(['dotnet', '--version'], capture_output=True, text=True, timeout=20)
    runtimes = subprocess.run(['dotnet', '--list-runtimes'], capture_output=True, text=True, timeout=20)
    net9 = [line for line in runtimes.stdout.splitlines() if line.startswith('Microsoft.NETCore.App 9.')]
    if dotnet.returncode != 0 or runtimes.returncode != 0 or not net9:
        raise SystemExit(f'DOTNET9_RUNTIME_NOT_AVAILABLE: sdk={dotnet.stdout.strip()} runtimes={runtimes.stdout.strip()}')

    # Pinned source bytes, never from the working tree.
    original_bytes = subprocess.check_output(
        ['git', '-C', source_core, 'show', f'{SOURCE_SHA}:{SOURCE_PATH}'], timeout=20)
    original = original_bytes.decode('utf-8').replace('\r\n', '\n')
    blob_sha = subprocess.check_output(
        ['git', '-C', source_core, 'rev-parse', f'{SOURCE_SHA}:{SOURCE_PATH}'],
        timeout=20).decode('ascii').strip()

    arm_a = make_arm_a(original)
    arm_b = make_arm_b(original)

    narrow = training_source(128, 8)
    wide = training_source(1, 1024)

    statements_narrow = narrow.count('x += ')
    statements_wide = wide.count('x += ')
    if statements_narrow != 1024 or statements_wide != 1024:
        raise SystemExit(f'STATEMENT_COUNT_MISMATCH: {statements_narrow}/{statements_wide}')

    actions = {
        'Native/A.cs': write_new(os.path.join(host, 'Native', 'A.cs'), arm_a),
        'Native/B.cs': write_new(os.path.join(host, 'Native', 'B.cs'), arm_b),
        'data/train-narrow.cs': write_new(os.path.join(host, 'data', 'train-narrow.cs'), narrow),
        'data/train-wide.cs': write_new(os.path.join(host, 'data', 'train-wide.cs'), wide),
        'data/heldout.cs': write_new(os.path.join(host, 'data', 'heldout.cs'), HELDOUT),
        'Runner.csproj': write_new(os.path.join(host, 'Runner.csproj'), CSPROJ),
    }

    diff = '\n'.join(difflib.unified_diff(
        arm_a.splitlines(), arm_b.splitlines(),
        fromfile='Native/A.cs', tofile='Native/B.cs', lineterm='')) + '\n'

    os.makedirs(out, exist_ok=False)
    write_new(os.path.join(out, 'source-ab.diff'), diff)

    manifest = {
        'id': 'AST-SIB-CACHE-01',
        'source_pin': SOURCE_SHA,
        'source_path': SOURCE_PATH,
        'source_blob_sha1': blob_sha,
        'source_sha256': sha256_text(original),
        'arm_a_sha256': sha256_text(arm_a),
        'arm_b_sha256': sha256_text(arm_b),
        'train_narrow_sha256': sha256_text(narrow),
        'train_wide_sha256': sha256_text(wide),
        'heldout_sha256': sha256_text(HELDOUT),
        'train_narrow_bytes': len(narrow.encode('utf-8')),
        'train_wide_bytes': len(wide.encode('utf-8')),
        'statements_per_profile': 1024,
        'dotnet_sdk_version': dotnet.stdout.strip(),
        'dotnet_net9_runtime': net9[0].split(' [')[0],
        'python_version': sys.version.split()[0],
        'roslyn_package': 'Microsoft.CodeAnalysis.CSharp 4.12.0',
        'budget': {'train_calls': 4, 'predict_calls': 128, 'warmups': 0, 'repeats': 0},
        'file_actions': actions,
    }
    write_new(os.path.join(out, 'manifest.json'),
              json.dumps(manifest, ensure_ascii=False, indent=2) + '\n')

    print('PREPARE_OK')
    print(json.dumps({k: v for k, v in manifest.items() if k != 'file_actions'},
                     ensure_ascii=False, indent=2))


if __name__ == '__main__':
    main()
