using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using MZikmund.DataContracts.Search;

namespace MZikmund.Web.Helpers;

public static class SearchHtml
{
	/// <summary>
	/// Renders text runs with the matching ones wrapped in <c>&lt;mark&gt;</c>. Every run is
	/// HTML-encoded, so text from a post can never become markup.
	/// </summary>
	public static IHtmlContent Highlight(IEnumerable<SearchTextSegment> segments)
	{
		StringBuilder builder = new();
		foreach (var segment in segments)
		{
			var text = HtmlEncoder.Default.Encode(segment.Text);
			builder.Append(segment.IsMatch ? $"<mark>{text}</mark>" : text);
		}

		return new HtmlString(builder.ToString());
	}
}
