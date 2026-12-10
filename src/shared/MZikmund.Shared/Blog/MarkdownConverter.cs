using System.Globalization;
using ColorCode.Styling;
using Markdig;
using Markdig.Extensions.MediaLinks;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdown.ColorCode;
using MZikmund.Shared.Demos;

namespace MZikmund.Web.Core.Services;

public class MarkdownConverter : IMarkdownConverter
{
	private readonly MarkdownPipeline _pipeline;

	public MarkdownConverter()
		: this(new DemoEmbedOptions(), NoDemoCatalogProvider.Instance)
	{
	}

	public MarkdownConverter(DemoEmbedOptions demos, IDemoCatalogProvider demoCatalog)
	{
		MarkdownPipelineBuilder builder = new();
		builder.Extensions.Add(new DemoMarkdownExtension(demos, demoCatalog));
		_pipeline = builder
			.UseAbbreviations()
			.UseAutoIdentifiers()
			.UseCitations()
			.UseCustomContainers()
			.UseDefinitionLists()
			.UseEmphasisExtras()
			.UseFigures()
			.UseFooters()
			.UseFootnotes()
			.UseGridTables()
			.UseMathematics()
			.UseMediaLinks()
			.UsePipeTables()
			.UseListExtras()
			.UseTaskLists()
			.UseDiagrams()
			.UseAutoLinks()
			.UseGenericAttributes()
			.UseBootstrap()
			.UseColorCode(HtmlFormatterType.Css)
			.Build();
	}

	public string ToHtml(string markdown) => Markdig.Markdown.ToHtml(Parse(markdown), _pipeline);

	public string ToHtmlWithSourceLines(string markdown)
	{
		var document = Parse(markdown);

		using StringWriter writer = new();
		HtmlRenderer renderer = new(writer);
		_pipeline.Setup(renderer);
		foreach (var block in document)
		{
			var line = block.Line.ToString(CultureInfo.InvariantCulture);
			if (block is CodeBlock)
			{
				// The ColorCode renderer ignores block attributes, so code gets an anchor wrapper instead.
				renderer.Write("<div data-line=\"").Write(line).Write("\">");
				renderer.Render(block);
				renderer.Write("</div>").WriteLine();
			}
			else
			{
				block.GetAttributes().AddProperty("data-line", line);
				renderer.Render(block);
			}
		}

		writer.Flush();
		return writer.ToString();
	}

	public string ToPlainText(string markdown) => Markdig.Markdown.ToPlainText(markdown, _pipeline);

	/// <summary>
	/// The page title is the only h1, so a post written with "#" headings is shifted one level down.
	/// </summary>
	private MarkdownDocument Parse(string markdown)
	{
		var document = Markdig.Markdown.Parse(markdown, _pipeline);
		var headings = document.Descendants<HeadingBlock>().ToList();
		if (headings.Any(heading => heading.Level == 1))
		{
			foreach (var heading in headings)
			{
				heading.Level = Math.Min(heading.Level + 1, 6);
			}
		}

		return document;
	}
}
