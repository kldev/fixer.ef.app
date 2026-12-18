using K.Fixer.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace K.Fixer.Persistence.Configurations;

internal static class EntityConfiguration
{
    extension<T>(EntityTypeBuilder<T> builder)
        where T : Entity
    {
        /// <summary>Key, public id, audit columns and the soft-delete filter every <see cref="Entity"/> table shares.</summary>
        public void ConfigureEntity(string table)
        {
            builder.ToTable(table);

            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).HasColumnName("id");
            builder.Property(x => x.Gid).HasColumnName("gid");
            builder.HasIndex(x => x.Gid).IsUnique();

            builder.Property(x => x.CreatedAt).HasColumnName("created_at");
            builder.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");
            builder.Property(x => x.ModifiedAt).HasColumnName("modified_at");
            builder.Property(x => x.ModifiedByUserId).HasColumnName("modified_by_user_id");
            builder.Property(x => x.IsDeleted).HasColumnName("is_deleted");
            builder.Property(x => x.DeletedAt).HasColumnName("deleted_at");

            builder.HasIndex(x => x.CreatedAt);
            builder.HasIndex(x => x.CreatedByUserId);
            builder.HasIndex(x => x.ModifiedAt);
            builder.HasIndex(x => x.ModifiedByUserId);

            // Soft-deleted rows never reach the application; IgnoreQueryFilters() is the way back in.
            builder.HasQueryFilter(x => !x.IsDeleted);
        }
    }
}
