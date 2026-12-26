using Idtp.Entity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Idtp.DBAccess.Configurations;

internal sealed class NationalityConfiguration : IEntityTypeConfiguration<Nationality>
{
    public void Configure(EntityTypeBuilder<Nationality> builder)
    {
        builder.ToTable("nationalities");

        builder.HasKey(n => n.CountryCode);
        builder.Property(n => n.CountryCode).HasColumnName("country_code").HasMaxLength(2);
        builder.Property(n => n.NameEn).HasColumnName("name_en").HasMaxLength(200).IsRequired();
        builder.Property(n => n.NameMy).HasColumnName("name_my").HasMaxLength(200).IsRequired();
        builder.Property(n => n.IsActive).HasColumnName("is_active");
    }
}
