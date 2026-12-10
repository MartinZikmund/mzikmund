using Microsoft.EntityFrameworkCore;
using MZikmund.DataContracts.Search;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Features.Search;

public static class SearchIndexBuilder
{
	/// <summary>
	/// Builds an index of every published post, plus the static pages.
	/// </summary>
	/// <remarks>
	/// Scheduled posts are indexed too and filtered by date when searching, because a post
	/// becomes visible without anything being written. Drafts and deleted posts never get in.
	/// </remarks>
	public static async Task<SearchIndex> BuildAsync(
		DatabaseContext dbContext,
		SearchStaticContent staticContent,
		CancellationToken cancellationToken = default)
	{
		var posts = await dbContext.Post
			.AsNoTracking()
			.Where(post => post.Status == PostStatus.Published && post.PublishedDate != null)
			.Select(post => new
			{
				post.Id,
				post.Title,
				post.RouteName,
				post.Abstract,
				post.Content,
				PublishedDate = post.PublishedDate!.Value,
				Tags = post.Tags.Select(tag => new TopicName(tag.DisplayName, tag.RouteName)).ToList(),
				Categories = post.Categories.Select(category => new TopicName(category.DisplayName, category.RouteName)).ToList(),
			})
			.AsSplitQuery()
			.ToListAsync(cancellationToken);

		List<SearchDocument> documents = new(posts.Count + staticContent.Entries.Count);
		Dictionary<(SearchTopicKind, string), (TopicName Name, List<DateTimeOffset> Dates)> topics = new();

		foreach (var post in posts)
		{
			var category = post.Categories.OrderBy(c => c.DisplayName, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
			documents.Add(new()
			{
				Kind = SearchResultKind.Post,
				Id = post.Id,
				Title = post.Title,
				Url = $"/blog/{post.RouteName}",
				Abstract = MarkdownPlainText.Extract(post.Abstract),
				Body = MarkdownPlainText.Extract(post.Content),
				Keywords = [.. post.Tags.Select(t => t.DisplayName), .. post.Categories.Select(c => c.DisplayName)],
				PublishedDate = post.PublishedDate,
				Category = category?.DisplayName,
				CategoryUrl = category is null ? null : $"/blog/categories/{category.RouteName}",
			});

			AddTopics(topics, SearchTopicKind.Tag, post.Tags, post.PublishedDate);
			AddTopics(topics, SearchTopicKind.Category, post.Categories, post.PublishedDate);
		}

		documents.AddRange(staticContent.Entries.Select(entry => new SearchDocument
		{
			Kind = SearchResultKind.App,
			Title = entry.Title,
			Url = entry.Url,
			Abstract = entry.Description,
			Keywords = entry.Keywords,
		}));

		return SearchIndex.Build(
			documents,
			topics.Select(topic => new SearchTopicEntry(topic.Key.Item1, topic.Value.Name.DisplayName, topic.Value.Name.RouteName, topic.Value.Dates)));
	}

	private static void AddTopics(
		Dictionary<(SearchTopicKind, string), (TopicName Name, List<DateTimeOffset> Dates)> topics,
		SearchTopicKind kind,
		List<TopicName> names,
		DateTimeOffset publishedDate)
	{
		foreach (var name in names)
		{
			if (!topics.TryGetValue((kind, name.RouteName), out var topic))
			{
				topics[(kind, name.RouteName)] = topic = (name, new());
			}

			topic.Dates.Add(publishedDate);
		}
	}

	private sealed record TopicName(string DisplayName, string RouteName);
}
