using System.Text;
using System.Text.RegularExpressions;
using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace MZikmund.Web.Core.Features.Search;

/// <summary>
/// Reduces a post's Markdown to the prose a visitor reads. Code is left out on purpose - fenced
/// blocks, inline spans and the bare gist URLs posts use to embed samples - so searching for a
/// common identifier does not match every post that happens to use it.
/// </summary>
public static partial class MarkdownPlainText
{
	private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();

	/// <summary>
	/// Returns the prose as a single line with single spaces, so offsets into it stay meaningful.
	/// </summary>
	public static string Extract(string? markdown)
	{
		if (string.IsNullOrWhiteSpace(markdown))
		{
			return "";
		}

		var document = Markdig.Markdown.Parse(GistLineRegex().Replace(markdown, ""), Pipeline);

		StringBuilder builder = new(markdown.Length);
		AppendBlocks(document, builder);
		return builder.ToString().TrimEnd();
	}

	private static void AppendBlocks(ContainerBlock container, StringBuilder builder)
	{
		foreach (var block in container)
		{
			switch (block)
			{
				case CodeBlock or HtmlBlock or LinkReferenceDefinitionGroup:
					break;
				case LeafBlock { Inline: { } inline }:
					AppendInlines(inline, builder);
					EndBlock(builder, block is HeadingBlock || block.Parent is TableCell);
					break;
				case ContainerBlock nested:
					AppendBlocks(nested, builder);
					break;
			}
		}
	}

	private static void AppendInlines(ContainerInline container, StringBuilder builder)
	{
		foreach (var inline in container)
		{
			switch (inline)
			{
				case LiteralInline literal:
					AppendText(literal.Content.AsSpan(), builder);
					break;
				case LineBreakInline:
					AppendText(" ", builder);
					break;
				case HtmlEntityInline entity:
					AppendText(entity.Transcoded.AsSpan(), builder);
					break;
				case LinkInline { IsImage: true } or LinkInline { IsAutoLink: true } or CodeInline or AutolinkInline or HtmlInline:
					break;
				case ContainerInline nested:
					AppendInlines(nested, builder);
					break;
			}
		}
	}

	private static void AppendText(ReadOnlySpan<char> text, StringBuilder builder)
	{
		foreach (var c in text)
		{
			if (!char.IsWhiteSpace(c))
			{
				builder.Append(c);
			}
			else if (builder.Length > 0 && builder[^1] != ' ')
			{
				builder.Append(' ');
			}
		}
	}

	// Headings and table cells carry no punctuation of their own, so they would run into what follows.
	private static void EndBlock(StringBuilder builder, bool needsSeparator)
	{
		while (builder.Length > 0 && builder[^1] == ' ')
		{
			builder.Length--;
		}

		if (builder.Length == 0)
		{
			return;
		}

		if (needsSeparator && !char.IsPunctuation(builder[^1]))
		{
			builder.Append(" ·");
		}

		builder.Append(' ');
	}

	[GeneratedRegex(@"^[ \t]*https://gist\.github\.com/\S+[ \t]*\r?$", RegexOptions.Multiline)]
	private static partial Regex GistLineRegex();
}
