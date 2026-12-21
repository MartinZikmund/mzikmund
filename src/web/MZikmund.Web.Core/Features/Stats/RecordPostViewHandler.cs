using MediatR;
using MZikmund.Web.Core.Features.Comments;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Data;

namespace MZikmund.Web.Core.Features.Stats;

public sealed class RecordPostViewHandler : IRequestHandler<RecordPostViewCommand, bool>
{
	private readonly DatabaseContext _dbContext;
	private readonly IDateProvider _dateProvider;
	private readonly UniqueVisitorTracker _visitors;
	private readonly PostViewBuffer _buffer;

	public RecordPostViewHandler(DatabaseContext dbContext, IDateProvider dateProvider, UniqueVisitorTracker visitors, PostViewBuffer buffer)
	{
		_dbContext = dbContext;
		_dateProvider = dateProvider;
		_visitors = visitors;
		_buffer = buffer;
	}

	public async Task<bool> Handle(RecordPostViewCommand request, CancellationToken cancellationToken)
	{
		if (PostViewBotFilter.IsBot(request.UserAgent))
		{
			return false;
		}

		var now = _dateProvider.UtcNow;
		if (!await CommentPostVisibility.IsPublicAsync(_dbContext.Post, request.PostId, now, cancellationToken))
		{
			return false;
		}

		var day = DateOnly.FromDateTime(now.UtcDateTime);
		var isNewVisitor = _visitors.IsFirstVisit(day, request.ClientIp, request.UserAgent, request.PostId);
		_buffer.Add(new(request.PostId, day, request.Source), new(1, isNewVisitor ? 1 : 0));
		return true;
	}
}
