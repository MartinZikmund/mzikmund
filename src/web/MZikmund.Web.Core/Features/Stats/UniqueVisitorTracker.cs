using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace MZikmund.Web.Core.Features.Stats;

/// <summary>
/// Tells whether a reader has already been counted on a post today, Plausible-style:
/// <c>SHA256(dailySalt + ip + userAgent + postId)</c>. The salt is random, lives only in memory and is
/// dropped after every UTC day together with the set of hashes, so a hash cannot be
/// reversed or linked across days. Per instance only.
/// </summary>
public sealed class UniqueVisitorTracker
{
	/// <summary>Bounds memory under a flood; past it, new readers still count as views.</summary>
	public const int DefaultCapacity = 500_000;

	private readonly Lock _lock = new();
	private readonly int _capacity;
	private DateOnly _day;
	private byte[] _salt = [];
	private HashSet<UInt128> _seen = new();

	public UniqueVisitorTracker(int capacity = DefaultCapacity) => _capacity = capacity;

	/// <summary>Hashes held for the current day.</summary>
	public int Count
	{
		get
		{
			lock (_lock)
			{
				return _seen.Count;
			}
		}
	}

	/// <summary>Drops the salt and hashes of any day before <paramref name="today"/>, even with no new visit.</summary>
	public void Expire(DateOnly today)
	{
		lock (_lock)
		{
			if (_day < today)
			{
				_salt = [];
				_seen = new();
			}
		}
	}

	public bool IsFirstVisit(DateOnly day, string? clientIp, string? userAgent, Guid postId)
	{
		lock (_lock)
		{
			if (day > _day)
			{
				_day = day;
				_salt = RandomNumberGenerator.GetBytes(32);
				_seen = new();
			}
			else if (day < _day || _salt.Length == 0)
			{
				// Straggler from before midnight; that day's set is gone.
				return false;
			}

			if (_seen.Count >= _capacity)
			{
				return false;
			}

			return _seen.Add(Hash(clientIp, userAgent, postId));
		}
	}

	private UInt128 Hash(string? clientIp, string? userAgent, Guid postId)
	{
		using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
		hash.AppendData(_salt);
		hash.AppendData(Encoding.UTF8.GetBytes(clientIp ?? ""));
		hash.AppendData([0]);
		hash.AppendData(Encoding.UTF8.GetBytes(userAgent ?? ""));
		hash.AppendData([0]);
		hash.AppendData(postId.ToByteArray());

		Span<byte> digest = stackalloc byte[32];
		hash.GetHashAndReset(digest);

		// 128 bits is plenty to tell a day's readers apart.
		return BinaryPrimitives.ReadUInt128LittleEndian(digest);
	}
}
