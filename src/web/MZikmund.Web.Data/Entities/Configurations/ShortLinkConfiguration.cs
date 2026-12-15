using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MZikmund.Web.Data.Entities.Configurations;

internal sealed class ShortLinkConfiguration : IEntityTypeConfiguration<ShortLinkEntity>
{
	public void Configure(EntityTypeBuilder<ShortLinkEntity> builder)
	{
		builder.Property(l => l.Id).ValueGeneratedNever();
		builder.Property(l => l.Slug).HasMaxLength(64);
		builder.Property(l => l.TargetUrl).HasMaxLength(2048);
		builder.Property(l => l.CreatedOn).HasConversion(new UtcDateTimeConverter());
		builder.Property(l => l.LastClickedOn).HasConversion(new UtcDateTimeConverter());

		builder.HasIndex(l => l.Slug).IsUnique();

		// One automatic link per post.
		builder.HasIndex(l => l.PostId)
			.IsUnique()
			.HasFilter("[PostId] IS NOT NULL");

		builder
			.HasOne(l => l.Post)
			.WithMany()
			.HasForeignKey(l => l.PostId)
			.OnDelete(DeleteBehavior.Cascade);
	}
}
