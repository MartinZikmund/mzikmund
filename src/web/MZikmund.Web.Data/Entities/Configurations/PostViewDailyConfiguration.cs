using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MZikmund.Web.Data.Entities.Configurations;

internal sealed class PostViewDailyConfiguration : IEntityTypeConfiguration<PostViewDailyEntity>
{
	public void Configure(EntityTypeBuilder<PostViewDailyEntity> builder)
	{
		builder.HasKey(v => new { v.PostId, v.Date, v.Source });

		// The dashboard filters by date range first.
		builder.HasIndex(v => v.Date);

		builder
			.HasOne(v => v.Post)
			.WithMany()
			.HasForeignKey(v => v.PostId)
			.OnDelete(DeleteBehavior.Cascade);
	}
}
