using Blog.Domain.Entities;
using Blog.Infrastructure.Database.EntityConfigurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Blog.Infrastructure.Database.EntityConfigurations;

internal sealed class ImageConfiguration : EntityBaseConfiguration<Image>
{
    public override void Configure(EntityTypeBuilder<Image> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.Name).HasMaxLength(200);

        builder.Property(x => x.FileName).HasMaxLength(260);

        builder.Property(x => x.AltText).HasMaxLength(400);

        builder.HasIndex(x => x.FileName).IsUnique();

        builder.HasIndex(x => x.Meta_CreatedDate).IsDescending();
    }
}