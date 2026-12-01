using System;
using System.Buffers.Binary;
using System.IO.Hashing;
using System.Security.Cryptography;

namespace HashPad.Models;

// Adapt the official CRC-32 implementation to the existing HashAlgorithm pipeline.
internal sealed class Crc32Algorithm : HashAlgorithm
{
	private readonly Crc32 _crc = new();

	public Crc32Algorithm()
	{
		HashSizeValue = 32;
		Initialize();
	}

	public override void Initialize() => _crc.Reset();

	protected override void HashCore(byte[] array, int ibStart, int cbSize)
	{
		_crc.Append(array.AsSpan(ibStart, cbSize));
	}

	protected override byte[] HashFinal()
	{
		// Crc32's byte API is little endian; MAME displays the numeric value.
		var result = new byte[4];
		BinaryPrimitives.WriteUInt32BigEndian(result, _crc.GetCurrentHashAsUInt32());
		return result;
	}
}
