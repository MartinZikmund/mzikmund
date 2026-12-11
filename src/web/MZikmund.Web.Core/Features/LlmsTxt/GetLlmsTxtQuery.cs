using MediatR;

namespace MZikmund.Web.Core.Features.LlmsTxt;

/// <summary>Builds /llms.txt (https://llmstxt.org) for the given site base URL.</summary>
public record GetLlmsTxtQuery(string BaseUrl) : IRequest<string>;
