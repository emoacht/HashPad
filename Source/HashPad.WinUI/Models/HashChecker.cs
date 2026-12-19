using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace HashPad.Models;

internal class HashChecker
{
	public static async Task<string> ComputeHashAsync(string filePath, HashType type, CancellationToken cancellationToken)
	{
		using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
		return await ComputeHashAsync(fs, type, null, cancellationToken);
	}

	public static async Task<string> ComputeHashAsync(Stream stream, HashType type, IProgress<StreamProgress> progress, CancellationToken cancellationToken)
	{
		using var algorithm = type.GetAlgorithm();
		return await ComputeHashAsync(stream, algorithm, progress, cancellationToken);
	}

	#region Base

	private static readonly TimeSpan _progressInterval = TimeSpan.FromMilliseconds(100);

	// Changed for migration.
	private static async Task<string> ComputeHashAsync(Stream stream, HashAlgorithm algorithm, IProgress<StreamProgress> progress, CancellationToken cancellationToken)
	{
		if (0 < stream.Position)
			stream.Seek(0, SeekOrigin.Begin);

		long totalLength = stream.Length;
		long position = 0;

		var computeTask = Task.Run(async () =>
		{
			cancellationToken.ThrowIfCancellationRequested();

			var buffer = new byte[81920];

			while (true)
			{
				int readLength = await stream.ReadAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false);
				if (readLength <= 0)
					break;

				algorithm.TransformBlock(buffer, 0, readLength, null, 0);
				Interlocked.Add(ref position, readLength);
			}

			algorithm.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
			return Convert.ToHexString(algorithm.Hash);
		});

		// Wait for compute task to complete while reporting progress.
		while (!computeTask.IsCompleted)
		{
			await Task.WhenAny(computeTask, Task.Delay(_progressInterval));
			progress?.Report(new StreamProgress(position: Interlocked.Read(ref position), totalLength));
		}

		try
		{
			// Compute task has already completed, cancelled, or faulted.
			// This await retrieves the outcome (hash value) or re-throws the exception from
			// compute task. CancellationToken.ThrowIfCancellationRequested throws OperationCanceledException,
			// and Stream.ReadAsync may throw TaskCanceledException which inherits OperationCanceledException.
			// So cancellation can be caught with OperationCanceledException.
			var value = await computeTask;

			progress?.Report(new StreamProgress(position: position, totalLength));

			return value;
		}
		finally
		{
			// Reset algorithm. This is particularly important when cancelled, or faulted.
			algorithm.Initialize();
		}
	}

	#endregion
}