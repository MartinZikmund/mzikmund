using System.Runtime.InteropServices;

namespace MZikmund.Web.Core.Features.Search;

/// <summary>
/// An immutable inverted index over the site's pages. Built once, then shared freely between
/// requests; a content change builds a new one and swaps the reference.
/// </summary>
public sealed class SearchIndex
{
	public const int MaxQueryLength = 100;
	public const int MaxQueryTerms = 8;

	// Where a word appears matters more than how often: title > tags and categories > abstract > body.
	private const float TitleWeight = 10f;
	private const float KeywordWeight = 5f;
	private const float AbstractWeight = 3f;
	private const float MaxBodyWeight = 2.5f;

	private const float PrefixQuality = 0.6f;
	private const float FuzzyQuality = 0.4f;

	private readonly SearchDocument[] _documents;
	private readonly string[] _terms;
	private readonly Posting[][] _postings;
	private readonly int[][] _termsByLength;
	private readonly IndexedTopic[] _topics;

	private SearchIndex(
		SearchDocument[] documents,
		string[] terms,
		Posting[][] postings,
		IndexedTopic[] topics)
	{
		_documents = documents;
		_terms = terms;
		_postings = postings;
		_topics = topics;

		List<int>[] byLength = new List<int>[terms.Length == 0 ? 0 : terms.Max(t => t.Length) + 1];
		for (var i = 0; i < terms.Length; i++)
		{
			(byLength[terms[i].Length] ??= new()).Add(i);
		}

		_termsByLength = byLength.Select(list => list?.ToArray() ?? []).ToArray();
	}

	[Flags]
	private enum Fields : byte
	{
		None = 0,
		Title = 1,
		Keywords = 2,
		Abstract = 4,
	}

	public static SearchIndex Empty { get; } = Build([], []);

	public int DocumentCount => _documents.Length;

	public int TermCount => _terms.Length;

	public static SearchIndex Build(IEnumerable<SearchDocument> documents, IEnumerable<SearchTopicEntry> topics)
	{
		var docs = documents.ToArray();
		Dictionary<string, List<Posting>> postings = new(StringComparer.Ordinal);
		Dictionary<string, TermStats> stats = new(StringComparer.Ordinal);

		for (var d = 0; d < docs.Length; d++)
		{
			var doc = docs[d];
			stats.Clear();

			AddField(stats, doc.Title, Fields.Title);
			foreach (var keyword in doc.Keywords)
			{
				AddField(stats, keyword, Fields.Keywords);
			}

			AddField(stats, doc.Abstract, Fields.Abstract);

			foreach (var token in SearchText.Tokenize(doc.Body))
			{
				ref var entry = ref CollectionsMarshal.GetValueRefOrAddDefault(stats, token.Term, out _);
				if (entry.BodyCount++ == 0)
				{
					entry.BodyOffset = token.Start;
				}
			}

			foreach (var (term, entry) in stats)
			{
				if (!postings.TryGetValue(term, out var list))
				{
					postings[term] = list = new();
				}

				list.Add(new(d, entry.Weight, entry.BodyCount > 0 ? entry.BodyOffset : -1));
			}
		}

		var terms = postings.Keys.ToArray();
		Array.Sort(terms, StringComparer.Ordinal);

		var indexedTopics = topics
			.Select(topic => new IndexedTopic(
				topic,
				SearchText.Tokenize(topic.DisplayName).Select(token => token.Term).ToArray(),
				topic.PostDates.Order().ToArray()))
			.ToArray();

		return new(docs, terms, terms.Select(term => postings[term].ToArray()).ToArray(), indexedTopics);
	}

	/// <summary>
	/// Folds a query into distinct words. Stop words are dropped, except the last word: while
	/// typing, "the" may be the start of "theme".
	/// </summary>
	public static List<string> ParseQuery(string? query)
	{
		List<string> words = new();
		if (string.IsNullOrWhiteSpace(query))
		{
			return words;
		}

		var tokens = SearchText.Tokenize(query.Length > MaxQueryLength ? query[..MaxQueryLength] : query);
		for (var i = 0; i < tokens.Count && words.Count < MaxQueryTerms; i++)
		{
			var term = tokens[i].Term;
			var isLast = i == tokens.Count - 1;
			if ((isLast || !SearchText.IsStopWord(term)) && !words.Contains(term))
			{
				words.Add(term);
			}
		}

		return words;
	}

	/// <summary>
	/// Finds the documents containing every query word, best match first.
	/// </summary>
	/// <param name="now">Documents published after this moment are left out.</param>
	public SearchIndexResult Search(string? query, DateTimeOffset now, int skip = 0, int take = 10, int maxTopics = 6)
	{
		var words = ParseQuery(query);
		if (words.Count == 0)
		{
			return SearchIndexResult.Empty;
		}

		var scores = new float[_documents.Length];
		var best = new float[_documents.Length];
		var matchedWords = new int[_documents.Length];
		var offsets = new int[_documents.Length];
		Array.Fill(offsets, int.MaxValue);

		var terms = new SearchQueryTerm[words.Count];
		for (var w = 0; w < words.Count; w++)
		{
			var word = words[w];
			Array.Clear(best);

			// A word nothing starts with is probably a typo, so only then look one edit away.
			var isFuzzy = !CollectPrefixMatches(word, best, offsets)
				&& word.Length >= SearchText.FuzzyMinLength
				&& CollectFuzzyMatches(word, best, offsets);
			terms[w] = new(word, isFuzzy);

			// A word found in few documents says more than one found in most of them. Counted per
			// query word, not per index term, so a rare word that merely starts the same way
			// cannot outrank the exact one.
			var matching = 0;
			foreach (var score in best)
			{
				if (score > 0)
				{
					matching++;
				}
			}

			var rarity = MathF.Log(1f + (float)_documents.Length / Math.Max(1, matching));
			for (var d = 0; d < best.Length; d++)
			{
				if (best[d] > 0)
				{
					scores[d] += best[d] * rarity;
					matchedWords[d]++;
				}
			}
		}

		List<SearchHit> hits = new();
		for (var d = 0; d < _documents.Length; d++)
		{
			var doc = _documents[d];
			if (matchedWords[d] == words.Count && (doc.PublishedDate is null || doc.PublishedDate <= now))
			{
				hits.Add(new(doc, scores[d], offsets[d] == int.MaxValue ? -1 : offsets[d]));
			}
		}

		hits.Sort(static (a, b) =>
		{
			var byScore = b.Score.CompareTo(a.Score);
			if (byScore != 0)
			{
				return byScore;
			}

			var byDate = Nullable.Compare(b.Document.PublishedDate, a.Document.PublishedDate);
			return byDate != 0 ? byDate : string.CompareOrdinal(a.Document.Title, b.Document.Title);
		});

		var page = hits.Skip(Math.Max(0, skip)).Take(Math.Max(0, take)).ToArray();
		return new(terms, hits.Count, page, FindTopics(words, now, maxTopics));
	}

	private static void AddField(Dictionary<string, TermStats> stats, string? text, Fields field)
	{
		foreach (var token in SearchText.Tokenize(text))
		{
			CollectionsMarshal.GetValueRefOrAddDefault(stats, token.Term, out _).Fields |= field;
		}
	}

	private bool CollectPrefixMatches(string word, float[] best, int[] offsets)
	{
		var index = Array.BinarySearch(_terms, word, StringComparer.Ordinal);
		if (index < 0)
		{
			index = ~index;
		}

		var any = false;
		for (; index < _terms.Length && _terms[index].StartsWith(word, StringComparison.Ordinal); index++)
		{
			Collect(index, _terms[index].Length == word.Length ? 1f : PrefixQuality, best, offsets);
			any = true;
		}

		return any;
	}

	private bool CollectFuzzyMatches(string word, float[] best, int[] offsets)
	{
		var any = false;
		for (var length = word.Length - 1; length <= word.Length + 1 && length < _termsByLength.Length; length++)
		{
			foreach (var index in _termsByLength[length])
			{
				if (SearchText.IsWithinOneEdit(word, _terms[index]))
				{
					Collect(index, FuzzyQuality, best, offsets);
					any = true;
				}
			}
		}

		return any;
	}

	private void Collect(int termIndex, float quality, float[] best, int[] offsets)
	{
		foreach (var posting in _postings[termIndex])
		{
			var score = posting.Weight * quality;
			if (score > best[posting.Document])
			{
				best[posting.Document] = score;
			}

			if (posting.BodyOffset >= 0 && posting.BodyOffset < offsets[posting.Document])
			{
				offsets[posting.Document] = posting.BodyOffset;
			}
		}
	}

	private SearchTopicHit[] FindTopics(List<string> words, DateTimeOffset now, int maxTopics)
	{
		List<SearchTopicHit> hits = new();
		foreach (var topic in _topics)
		{
			if (!words.TrueForAll(word => MatchesTopic(word, topic.Terms)))
			{
				continue;
			}

			var visible = topic.Dates.AsSpan().BinarySearch(now);
			visible = visible < 0 ? ~visible : visible + 1;
			if (visible > 0)
			{
				hits.Add(new(topic.Entry, visible));
			}
		}

		return hits
			.OrderByDescending(hit => hit.PostCount)
			.ThenBy(hit => hit.Topic.DisplayName, StringComparer.OrdinalIgnoreCase)
			.Take(Math.Max(0, maxTopics))
			.ToArray();
	}

	private static bool MatchesTopic(string word, string[] topicTerms)
	{
		foreach (var term in topicTerms)
		{
			if (term.StartsWith(word, StringComparison.Ordinal))
			{
				return true;
			}
		}

		if (word.Length < SearchText.FuzzyMinLength)
		{
			return false;
		}

		foreach (var term in topicTerms)
		{
			if (SearchText.IsWithinOneEdit(word, term))
			{
				return true;
			}
		}

		return false;
	}

	private readonly record struct Posting(int Document, float Weight, int BodyOffset);

	private readonly record struct IndexedTopic(SearchTopicEntry Entry, string[] Terms, DateTimeOffset[] Dates);

	private struct TermStats
	{
		public Fields Fields;
		public int BodyCount;
		public int BodyOffset;

		// Repeats in the body count for a little, and never for more than an abstract match.
		public readonly float Weight =>
			(Fields.HasFlag(Fields.Title) ? TitleWeight : 0f)
			+ (Fields.HasFlag(Fields.Keywords) ? KeywordWeight : 0f)
			+ (Fields.HasFlag(Fields.Abstract) ? AbstractWeight : 0f)
			+ (BodyCount > 0 ? MathF.Min(MaxBodyWeight, 1f + 0.5f * MathF.Log2(BodyCount)) : 0f);
	}
}
