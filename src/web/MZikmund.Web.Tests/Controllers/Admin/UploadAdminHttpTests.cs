using System.Net;
using System.Net.Http.Headers;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using MZikmund.DataContracts.Blobs;
using MZikmund.Web.Controllers.Admin;
using MZikmund.Web.Core.Features.Files;
using MZikmund.Web.Core.Features.Images;

namespace MZikmund.Web.Tests.Controllers.Admin;

public class UploadAdminHttpTests
{
	private static readonly StorageItemInfo Uploaded = new("2026/12/03/photo.png", null, null, 3);

	[Theory]
	[InlineData("/api/v1/admin/images")]
	[InlineData("/api/v1/admin/files")]
	public async Task Upload_WithoutDesiredFileName_UsesUploadedFileName(string url)
	{
		// Arrange
		List<string> fileNames = new();
		Mock<IMediator> mediator = new();
		mediator
			.Setup(x => x.Send(It.IsAny<UploadImageCommand>(), It.IsAny<CancellationToken>()))
			.Callback<IRequest<StorageItemInfo>, CancellationToken>((c, _) => fileNames.Add(((UploadImageCommand)c).FileName))
			.ReturnsAsync(Uploaded);
		mediator
			.Setup(x => x.Send(It.IsAny<UploadFileCommand>(), It.IsAny<CancellationToken>()))
			.Callback<IRequest<StorageItemInfo>, CancellationToken>((c, _) => fileNames.Add(((UploadFileCommand)c).FileName))
			.ReturnsAsync(Uploaded);
		using var host = await StartHostAsync(mediator);
		using var client = host.GetTestClient();

		// Act
		var response = await client.PostAsync(url, CreateFileContent("photo.png"));

		// Assert
		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		Assert.Equal("photo.png", Assert.Single(fileNames));
	}

	[Fact]
	public async Task Upload_WithDesiredFileName_UsesDesiredNameWithOriginalExtension()
	{
		// Arrange
		List<string> fileNames = new();
		Mock<IMediator> mediator = new();
		mediator
			.Setup(x => x.Send(It.IsAny<UploadImageCommand>(), It.IsAny<CancellationToken>()))
			.Callback<IRequest<StorageItemInfo>, CancellationToken>((c, _) => fileNames.Add(((UploadImageCommand)c).FileName))
			.ReturnsAsync(Uploaded);
		using var host = await StartHostAsync(mediator);
		using var client = host.GetTestClient();

		// Act
		var response = await client.PostAsync("/api/v1/admin/images?desiredFileName=hero", CreateFileContent("photo.png"));

		// Assert
		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		Assert.Equal("hero.png", Assert.Single(fileNames));
	}

	private static MultipartFormDataContent CreateFileContent(string fileName)
	{
		ByteArrayContent file = new(new byte[] { 1, 2, 3 });
		file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
		return new MultipartFormDataContent { { file, "file", fileName } };
	}

	private static async Task<IHost> StartHostAsync(Mock<IMediator> mediator) =>
		await new HostBuilder()
			.ConfigureWebHost(web => web
				.UseTestServer()
				.ConfigureServices(services =>
				{
					services.AddLogging();
					services.AddSingleton(mediator.Object);
					services.AddControllers().AddApplicationPart(typeof(ImagesAdminController).Assembly);
					services.AddAuthentication();
					services.AddAuthorization(options => options.AddPolicy("AdminPolicy", policy => policy.RequireAssertion(_ => true)));
				})
				.Configure(app =>
				{
					app.UseRouting();
					app.UseAuthentication();
					app.UseAuthorization();
					app.UseEndpoints(endpoints => endpoints.MapControllers());
				}))
			.StartAsync();
}
