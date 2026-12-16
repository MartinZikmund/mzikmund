using System.Reflection;
using MZikmund.Api.Client;
using MZikmund.Api.Serialization;
using Refit;

namespace MZikmund.Web.Tests.Serialization;

// Refit 18 no longer falls back to reflection, so a type missing from the context fails only at runtime.
public class MZikmundApiSerializerCoverageTests
{
	private static readonly HashSet<Type> NonJsonTypes =
	[
		typeof(string), typeof(Guid), typeof(DateTime), typeof(DateTimeOffset), typeof(CancellationToken),
		typeof(HttpResponseMessage), typeof(IApiResponse), typeof(StreamPart), typeof(Stream),
	];

	[Fact]
	public void Default_HasTypeInfoForEveryRequestBodyAndResponse()
	{
		// Arrange
		var context = MZikmundApiSerializerContext.Default;
		var types = typeof(IMZikmundApi).GetMethods()
			.SelectMany(method => method.GetParameters()
				.Where(p => p.GetCustomAttribute<QueryAttribute>() is null)
				.Select(p => Nullable.GetUnderlyingType(p.ParameterType) ?? p.ParameterType)
				.Append(Unwrap(method.ReturnType)))
			.Where(type => !type.IsPrimitive && !type.IsEnum && !NonJsonTypes.Contains(type))
			.Distinct();

		// Act
		var missing = string.Join(", ", types.Where(type => context.GetTypeInfo(type) is null));

		// Assert
		Assert.True(missing.Length == 0, $"Add [JsonSerializable] for: {missing}");
	}

	private static Type Unwrap(Type type)
	{
		while (type.IsGenericType &&
			type.GetGenericTypeDefinition() is var definition &&
			(definition == typeof(Task<>) || definition == typeof(ApiResponse<>) || definition == typeof(IApiResponse<>)))
		{
			type = type.GetGenericArguments()[0];
		}

		return type;
	}
}
