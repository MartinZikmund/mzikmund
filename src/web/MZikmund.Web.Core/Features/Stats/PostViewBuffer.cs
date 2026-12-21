using System.Runtime.InteropServices;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Features.Stats;

public readonly record struct PostViewKey(Guid PostId, DateOnly Date, PostViewSource Source);

public readonly record struct PostViewCounts(int Views, int Visitors)
{
	public static PostViewCounts operator +(PostViewCounts left, PostViewCounts right) =>
		new(left.Views + right.Views, left.Visitors + right.Visitors);
}

/// <summary>
/// View counts waiting to be written, so the database sees one upsert per post and day instead of
/// one write per view.
/// </summary>
public sealed class PostViewBuffer
{
	private readonly Lock _lock = new();
	private Dictionary<PostViewKey, PostViewCounts> _pending = new();

	public bool IsEmpty
	{
		get
		{
			lock (_lock)
			{
				return _pending.Count == 0;
			}
		}
	}

	public void Add(PostViewKey key, PostViewCounts counts)
	{
		lock (_lock)
		{
			ref var current = ref CollectionsMarshal.GetValueRefOrAddDefault(_pending, key, out _);
			current += counts;
		}
	}

	/// <summary>Takes everything buffered so far and leaves the buffer empty.</summary>
	public IReadOnlyDictionary<PostViewKey, PostViewCounts> Drain()
	{
		lock (_lock)
		{
			if (_pending.Count == 0)
			{
				return new Dictionary<PostViewKey, PostViewCounts>();
			}

			var drained = _pending;
			_pending = new();
			return drained;
		}
	}
}
