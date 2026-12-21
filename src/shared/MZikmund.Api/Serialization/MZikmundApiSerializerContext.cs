using System.Collections.Immutable;
using System.Text.Json.Serialization;
using MZikmund.DataContracts;
using MZikmund.DataContracts.Apps;
using MZikmund.DataContracts.Blobs;
using MZikmund.DataContracts.Blog;
using MZikmund.DataContracts.Blog.Comments;
using MZikmund.DataContracts.Search;
using MZikmund.DataContracts.ShortLinks;
using MZikmund.DataContracts.Speaking;
using MZikmund.DataContracts.Stats;
using MZikmund.DataContracts.Storage;
using MZikmund.DataContracts.Videos;
using Refit;

namespace MZikmund.Api.Serialization;

/// <summary>
/// Generated class for System.Text.Json Serialization for MZikmund API models
/// </summary>
/// <remarks>
/// When using the JsonSerializerContext you must add the JsonSerializableAttribute
/// for each type that you may need to serialize / deserialize including both the
/// concrete type and any interface that the concrete type implements.
/// For more information on the JsonSerializerContext see:
/// https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/source-generation?WT.mc_id=DT-MVP-5002924
/// </remarks>
// Post types
[JsonSerializable(typeof(Post))]
[JsonSerializable(typeof(PostAdmin))]
[JsonSerializable(typeof(Post[]))]
[JsonSerializable(typeof(IEnumerable<Post>))]
[JsonSerializable(typeof(IImmutableList<Post>))]
[JsonSerializable(typeof(ImmutableList<Post>))]
[JsonSerializable(typeof(ApiResponse<Post>))]

// PostListItem types
[JsonSerializable(typeof(PostListItem))]
[JsonSerializable(typeof(PostListItem[]))]
[JsonSerializable(typeof(IEnumerable<PostListItem>))]
[JsonSerializable(typeof(IImmutableList<PostListItem>))]
[JsonSerializable(typeof(ImmutableList<PostListItem>))]
[JsonSerializable(typeof(PagedResponse<PostListItem>))]
[JsonSerializable(typeof(ApiResponse<PagedResponse<PostListItem>>))]

// Category types
[JsonSerializable(typeof(Category))]
[JsonSerializable(typeof(Category[]))]
[JsonSerializable(typeof(IEnumerable<Category>))]
[JsonSerializable(typeof(IImmutableList<Category>))]
[JsonSerializable(typeof(ImmutableList<Category>))]
[JsonSerializable(typeof(ApiResponse<Category>))]
[JsonSerializable(typeof(ApiResponse<Category[]>))]

// CategoryWithPostCount types
[JsonSerializable(typeof(CategoryWithPostCount))]
[JsonSerializable(typeof(CategoryWithPostCount[]))]
[JsonSerializable(typeof(IEnumerable<CategoryWithPostCount>))]
[JsonSerializable(typeof(IImmutableList<CategoryWithPostCount>))]
[JsonSerializable(typeof(ImmutableList<CategoryWithPostCount>))]

// Tag types
[JsonSerializable(typeof(Tag))]
[JsonSerializable(typeof(Tag[]))]
[JsonSerializable(typeof(IEnumerable<Tag>))]
[JsonSerializable(typeof(IImmutableList<Tag>))]
[JsonSerializable(typeof(ImmutableList<Tag>))]
[JsonSerializable(typeof(ApiResponse<Tag>))]
[JsonSerializable(typeof(ApiResponse<Tag[]>))]

// TagWithPostCount types
[JsonSerializable(typeof(TagWithPostCount))]
[JsonSerializable(typeof(TagWithPostCount[]))]
[JsonSerializable(typeof(IEnumerable<TagWithPostCount>))]
[JsonSerializable(typeof(IImmutableList<TagWithPostCount>))]
[JsonSerializable(typeof(ImmutableList<TagWithPostCount>))]

// Storage items
[JsonSerializable(typeof(StorageItemType))]
[JsonSerializable(typeof(StorageItemInfo))]
[JsonSerializable(typeof(PagedResponse<StorageItemInfo>))]
[JsonSerializable(typeof(ApiResponse<PagedResponse<StorageItemInfo>>))]

// ImageVariants
[JsonSerializable(typeof(ImageVariant))]
[JsonSerializable(typeof(ImageVariant[]))]
[JsonSerializable(typeof(IEnumerable<ImageVariant>))]
[JsonSerializable(typeof(ApiResponse<ImageVariant[]>))]

// Video types
[JsonSerializable(typeof(VideoDto))]
[JsonSerializable(typeof(VideoDto[]))]
[JsonSerializable(typeof(IEnumerable<VideoDto>))]
[JsonSerializable(typeof(IImmutableList<VideoDto>))]
[JsonSerializable(typeof(ImmutableList<VideoDto>))]
[JsonSerializable(typeof(List<VideoDto>))]
[JsonSerializable(typeof(ApiResponse<List<VideoDto>>))]

// Search types
[JsonSerializable(typeof(SearchResponse))]
[JsonSerializable(typeof(ApiResponse<SearchResponse>))]
[JsonSerializable(typeof(SearchResultKind))]
[JsonSerializable(typeof(SearchTopicKind))]

// App types
[JsonSerializable(typeof(AppDto))]
[JsonSerializable(typeof(List<AppDto>))]
[JsonSerializable(typeof(ApiResponse<List<AppDto>>))]
[JsonSerializable(typeof(AppStoreKind))]

// Speaking types
[JsonSerializable(typeof(SpeakingDto))]
[JsonSerializable(typeof(ApiResponse<SpeakingDto>))]
[JsonSerializable(typeof(DateOnly))]

// Comment types
[JsonSerializable(typeof(CommentDto))]
[JsonSerializable(typeof(CommentDto[]))]
[JsonSerializable(typeof(IEnumerable<CommentDto>))]
[JsonSerializable(typeof(PagedResponse<CommentDto>))]
[JsonSerializable(typeof(ApiResponse<CommentDto>))]
[JsonSerializable(typeof(ApiResponse<PagedResponse<CommentDto>>))]
[JsonSerializable(typeof(CreateCommentRequest))]
[JsonSerializable(typeof(UpdateCommentRequest))]
[JsonSerializable(typeof(ReportCommentRequest))]
[JsonSerializable(typeof(CommentProfile))]
[JsonSerializable(typeof(UpdateCommentProfileRequest))]
[JsonSerializable(typeof(ApiResponse<CommentProfile>))]
[JsonSerializable(typeof(CommentStatus))]
[JsonSerializable(typeof(CommentReportReason))]
[JsonSerializable(typeof(CommentSortOrder))]

// Comment moderation types
[JsonSerializable(typeof(CommentModerationDto))]
[JsonSerializable(typeof(CommentModerationDto[]))]
[JsonSerializable(typeof(IEnumerable<CommentModerationDto>))]
[JsonSerializable(typeof(PagedResponse<CommentModerationDto>))]
[JsonSerializable(typeof(ApiResponse<PagedResponse<CommentModerationDto>>))]

// Comment report types
[JsonSerializable(typeof(CommentReportDto))]
[JsonSerializable(typeof(CommentReportDto[]))]
[JsonSerializable(typeof(IEnumerable<CommentReportDto>))]
[JsonSerializable(typeof(PagedResponse<CommentReportDto>))]
[JsonSerializable(typeof(ApiResponse<PagedResponse<CommentReportDto>>))]

// Short link types
[JsonSerializable(typeof(ShortLink))]
[JsonSerializable(typeof(ShortLink[]))]
[JsonSerializable(typeof(ApiResponse<ShortLink>))]
[JsonSerializable(typeof(ApiResponse<ShortLink[]>))]
[JsonSerializable(typeof(long))]

// Stats types
[JsonSerializable(typeof(SiteStatsDto))]
[JsonSerializable(typeof(ApiResponse<SiteStatsDto>))]

// Common types
[JsonSerializable(typeof(ApiResponse<object?>))]
[JsonSerializable(typeof(ApiResponse<int>))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(Guid))]
[JsonSerializable(typeof(DateTimeOffset))]
[JsonSerializable(typeof(DateTimeOffset?))]

[JsonSourceGenerationOptions(
	PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
	DefaultIgnoreCondition = JsonIgnoreCondition.Never,
	UseStringEnumConverter = true,
	WriteIndented = false)]
public partial class MZikmundApiSerializerContext : JsonSerializerContext
{
}
