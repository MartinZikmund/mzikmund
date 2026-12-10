using System.Net;
using Markdig;
using Markdig.Parsers;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace MZikmund.Shared.Demos;

/// <summary>
/// Turns a line holding only <c>[demo …]</c> into a click-to-load demo placeholder. Being a block parser,
/// it leaves shortcodes inside code blocks, code spans and running text alone.
/// </summary>
public sealed class DemoMarkdownExtension(DemoEmbedOptions options, IDemoCatalogProvider catalog) : IMarkdownExtension
{
	public void Setup(MarkdownPipelineBuilder pipeline)
	{
		if (!pipeline.BlockParsers.Contains<DemoBlockParser>())
		{
			pipeline.BlockParsers.Insert(0, new DemoBlockParser());
		}
	}

	public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer)
	{
		if (renderer is HtmlRenderer html && !html.ObjectRenderers.Contains<DemoBlockRenderer>())
		{
			html.ObjectRenderers.Insert(0, new DemoBlockRenderer(options, catalog));
		}
	}
}

public sealed class DemoBlock(BlockParser parser) : LeafBlock(parser)
{
	public IReadOnlyDictionary<string, string> ShortcodeAttributes { get; init; } = new Dictionary<string, string>();

	public string? ParseError { get; init; }
}

public sealed class DemoBlockParser : BlockParser
{
	public DemoBlockParser()
	{
		OpeningCharacters = ['['];
	}

	public override BlockState TryOpen(BlockProcessor processor)
	{
		if (processor.IsCodeIndent)
		{
			return BlockState.None;
		}

		var line = processor.Line;
		if (!DemoShortcode.TryParse(line.ToString(), out var attributes, out var error))
		{
			return BlockState.None;
		}

		processor.NewBlocks.Push(new DemoBlock(this)
		{
			ShortcodeAttributes = attributes,
			ParseError = error,
			Line = processor.LineIndex,
			Column = processor.Column,
			Span = new SourceSpan(line.Start, line.End),
		});
		return BlockState.BreakDiscard;
	}
}

public sealed class DemoBlockRenderer(DemoEmbedOptions options, IDemoCatalogProvider catalog) : HtmlObjectRenderer<DemoBlock>
{
	protected override void Write(HtmlRenderer renderer, DemoBlock block)
	{
		DemoEmbed? embed = null;
		var error = block.ParseError;
		if (error is null)
		{
			try
			{
				embed = DemoShortcode.Resolve(block.ShortcodeAttributes, options, catalog.Current);
			}
			catch (DemoShortcodeException ex)
			{
				error = ex.Message;
			}
		}

		// Plain-text rendering (reading time, excerpts) only wants the title.
		if (!renderer.EnableHtmlForBlock)
		{
			if (embed is not null)
			{
				renderer.WriteLine(WebUtility.HtmlEncode(embed.Title));
			}

			return;
		}

		var attributes = RenderAttributes(block);
		renderer.WriteLine(embed is null
			? DemoShortcode.RenderError(error ?? "Invalid demo shortcode.", attributes)
			: DemoShortcode.Render(embed, attributes));
	}

	// Picks up data-line from the editor preview; class is owned by the shortcode markup.
	private static string? RenderAttributes(DemoBlock block)
	{
		var properties = block.TryGetAttributes()?.Properties;
		if (properties is null || properties.Count == 0)
		{
			return null;
		}

		return string.Concat(properties.Select(p => $" {p.Key}=\"{WebUtility.HtmlEncode(p.Value ?? "")}\""));
	}
}
