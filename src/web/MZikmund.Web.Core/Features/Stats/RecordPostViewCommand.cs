using MediatR;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Features.Stats;

/// <summary>
/// One read of a post, reported by the page's view beacon. The IP and user agent only feed the
/// in-memory visitor hash and are never stored.
/// </summary>
/// <returns>True when the view was counted.</returns>
public record RecordPostViewCommand(Guid PostId, PostViewSource Source, string? ClientIp, string? UserAgent) : IRequest<bool>;
