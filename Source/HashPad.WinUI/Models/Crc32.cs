using System;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace HashPad.Models;

/// <summary>
/// Wrapper class for <see cref="System.IO.Hashing.Crc32"/>
/// </summary>
internal sealed partial class Crc32 : HashAlgorithm
{
	private readonly System.IO.Hashing.Crc32 _crc;

	private Crc32()
	{
		HashSizeValue = 32;
		_crc = new System.IO.Hashing.Crc32();
	}

	public static new Crc32 Create() => new Crc32();

	public override void Initialize() => _crc.Reset();

	protected override void HashCore(byte[] array, int ibStart, int cbSize)
	{
		_crc.Append(array.AsSpan(ibStart, cbSize));
	}

	protected override byte[] HashFinal()
	{
		var destination = new byte[4];
		BinaryPrimitives.WriteUInt32BigEndian(destination, _crc.GetCurrentHashAsUInt32());
		Initialize();
		return destination;
	}
}