using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using HashPad.Models;

namespace HashPad.Test;

[TestClass]
public sealed class Crc32Test
{
	private HashAlgorithm _algorithm;

	[TestInitialize]
	public void Initialize()
	{
		_algorithm = HashType.Crc_32.GetAlgorithm();
		// System.IO.Hashing.Crc32 is not disposable.
	}

	[TestMethod]
	public async Task BasicTest()
	{
		foreach (var (text, expected) in new[] {
			(text: "", expected: "00000000"),
			(text: "123456789", expected: "CBF43926"),
			(text: "abc", expected: "352441C2"),
			(text: "a", expected: "E8B7BE43")})
		{
			var data = Encoding.ASCII.GetBytes(text);
			Assert.AreEqual(expected, Convert.ToHexString(_algorithm.ComputeHash(data)), $"Vector: {text}");

			using var stream = new MemoryStream(data);
			Assert.AreEqual(expected, await HashChecker.ComputeHashAsync(stream, HashType.Crc_32, null, CancellationToken.None), $"Stream {text}");
		}
	}

	[TestMethod]
	public void BlockTest()
	{
		var digits = Encoding.ASCII.GetBytes("123456789");
		_algorithm.Initialize();
		_algorithm.TransformBlock(digits, 0, 4, null, 0);
		_algorithm.TransformFinalBlock(digits, 4, 5);
		Assert.AreEqual("CBF43926", Convert.ToHexString(_algorithm.Hash), "Incremental hashing");
	}

	[TestMethod]
	public async Task LargeTest()
	{
		var zeros = new byte[100000];
		_algorithm.Initialize();
		Assert.AreEqual("D411957D", Convert.ToHexString(_algorithm.ComputeHash(zeros)), "Multiple stream buffers");

		using var stream = new MemoryStream(zeros);
		Assert.AreEqual("D411957D", await HashChecker.ComputeHashAsync(stream, HashType.Crc_32, null, CancellationToken.None), "Large stream");
	}
}