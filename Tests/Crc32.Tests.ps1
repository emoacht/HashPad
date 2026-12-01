# Run with PowerShell 7 on .NET 8 or later: pwsh -File Tests/Crc32.Tests.ps1
param([string]$HashingAssembly = "$env:USERPROFILE/.nuget/packages/system.io.hashing/8.0.0/lib/net8.0/System.IO.Hashing.dll")
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath $HashingAssembly)) { throw 'Restore System.IO.Hashing 8.0.0 first, or pass -HashingAssembly with its DLL path.' }
Add-Type -Path $HashingAssembly
$references = @(Get-ChildItem (Join-Path $PSHOME ref) -Filter *.dll | ForEach-Object FullName) + $HashingAssembly
$models = Join-Path $PSScriptRoot '../Source/HashPad/Models'
$sources = @('Crc32Algorithm.cs', 'HashType.cs', 'HashChecker.cs', 'StreamProgress.cs') | ForEach-Object {
    [IO.File]::ReadAllText((Join-Path $models $_)) -replace '(?m)^using .*;\r?\n', '' -replace 'namespace HashPad.Models;', ''
}
Add-Type -TypeDefinition (@'
using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Hashing;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
namespace HashPad.Models {
'@ + ($sources -join "`n") + @'
public static class Crc32Tests
{
    private static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
    }

    public static void Run()
    {
        using var algorithm = HashType.Crc32.GetAlgorithm();
        foreach (var vector in new[] {
            (Text: "", Expected: "00000000"),
            (Text: "123456789", Expected: "CBF43926"),
            (Text: "abc", Expected: "352441C2"),
            (Text: "a", Expected: "E8B7BE43") })
        {
            var data = Encoding.ASCII.GetBytes(vector.Text);
            Check(Convert.ToHexString(algorithm.ComputeHash(data)) == vector.Expected, "Vector: " + vector.Text);
            using var stream = new MemoryStream(data);
            stream.Position = data.Length;
            Check(HashChecker.ComputeHashAsync(stream, HashType.Crc32, null, CancellationToken.None)
                .GetAwaiter().GetResult() == vector.Expected, "Stream: " + vector.Text);
        }

        byte[] digits = Encoding.ASCII.GetBytes("123456789");
        algorithm.Initialize();
        algorithm.TransformBlock(digits, 0, 4, null, 0);
        algorithm.TransformFinalBlock(digits, 4, 5);
        Check(Convert.ToHexString(algorithm.Hash) == "CBF43926", "Incremental hashing");

        byte[] zeros = new byte[100000];
        Check(Convert.ToHexString(algorithm.ComputeHash(zeros)) == "D411957D", "Multiple stream buffers");
        using var largeStream = new MemoryStream(zeros);
        Check(HashChecker.ComputeHashAsync(largeStream, HashType.Crc32, null, CancellationToken.None)
            .GetAwaiter().GetResult() == "D411957D", "Large stream");

        foreach (bool preferSha3 in new[] { false, true })
            Check(HashTypeHelper.TryGetHashType(8, preferSha3, out var type) && type == HashType.Crc32, "Detection");
        Check(HashType.Crc32.GetHexStringLength() == 8, "Hex length");
        Check(HashType.Crc32.ToNameString() == "CRC-32", "Display name");
        Check(HashType.Crc32.ToFunctionString() == "CRC-32", "Group name");
        Check((int)HashType.Md5 == 1 && (int)HashType.Sha3_512 == 8, "Existing settings values");
    }
}
}
'@) -ReferencedAssemblies $references -CompilerOptions '/nowarn:1701'
[HashPad.Models.Crc32Tests]::Run()
Write-Output 'CRC-32 tests passed.'
