namespace MZikmund.Resources;

public static class FontResources
{
	public static FontFamily IconFont => ResourceAccessor.GetResource<FontFamily>("MzIconFontFamily");

	public static FontFamily IconFilledFont => ResourceAccessor.GetResource<FontFamily>("MzIconFilledFontFamily");
}
