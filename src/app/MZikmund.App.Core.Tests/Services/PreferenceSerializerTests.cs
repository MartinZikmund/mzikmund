using MZikmund.Services.Preferences;

namespace MZikmund.App.Core.Tests.Services;

// Payloads below are exactly what Newtonsoft.Json wrote into the settings containers before the switch.
public class PreferenceSerializerTests
{
	[Theory]
	[InlineData("0", AppTheme.System)]
	[InlineData("1", AppTheme.Light)]
	[InlineData("2", AppTheme.Dark)]
	public void Deserialize_ReadsEnumsSavedByNewtonsoftAsNumbers(string saved, AppTheme expected)
	{
		Assert.Equal(expected, PreferenceSerializer.Deserialize<AppTheme>(saved));
	}

	[Fact]
	public void Deserialize_ReadsEnumsSavedAsNames()
	{
		Assert.Equal(AppTheme.Dark, PreferenceSerializer.Deserialize<AppTheme>("\"Dark\""));
	}

	[Theory]
	[InlineData("\"2026-12-17T10:30:00+01:00\"", "2026-12-17T10:30:00+01:00")]
	[InlineData("\"2026-12-17T09:30:00.1234567+00:00\"", "2026-12-17T09:30:00.1234567+00:00")]
	[InlineData("\"2026-12-17T09:30:00Z\"", "2026-12-17T09:30:00+00:00")]
	public void Deserialize_ReadsNullableDateTimeOffsetSavedByNewtonsoft(string saved, string expected)
	{
		var result = PreferenceSerializer.Deserialize<DateTimeOffset?>(saved);

		Assert.Equal(DateTimeOffset.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), result);
	}

	[Fact]
	public void Deserialize_ReadsSavedNullAsNull()
	{
		Assert.Null(PreferenceSerializer.Deserialize<DateTimeOffset?>("null"));
	}

	[Fact]
	public void Serialize_WritesEnumsAsNumbersLikeBefore()
	{
		Assert.Equal("2", PreferenceSerializer.Serialize(AppTheme.Dark));
	}

	[Fact]
	public void Serialize_WritesDatesInTheSameFormatAsBefore()
	{
		var value = new DateTimeOffset(2026, 12, 17, 10, 30, 0, TimeSpan.FromHours(1));

		Assert.Equal("\"2026-12-17T10:30:00+01:00\"", PreferenceSerializer.Serialize<DateTimeOffset?>(value));
		Assert.Equal("null", PreferenceSerializer.Serialize<DateTimeOffset?>(null));
	}

	[Fact]
	public void RoundTrip_KeepsTheValue()
	{
		DateTimeOffset? value = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.FromHours(-5));

		var result = PreferenceSerializer.Deserialize<DateTimeOffset?>(PreferenceSerializer.Serialize(value));

		Assert.Equal(value, result);
		Assert.Equal(value!.Value.Offset, result!.Value.Offset);
	}

	[Fact]
	public void Deserialize_ThrowsForGarbage()
	{
		Assert.ThrowsAny<Exception>(() => PreferenceSerializer.Deserialize<AppTheme>("not json"));
	}
}
