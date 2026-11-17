using LVTN_HoangHung.Models;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Data;

public partial class AppDbContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        CatalogConcurrency.Configure(modelBuilder);
        modelBuilder.Entity<NHA_CUNG_CAP>()
            .HasIndex(x => x.ten_ncc, "UQ_NHA_CUNG_CAP_ten").IsUnique();
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new InvalidOperationException(CatalogConcurrency.ConflictMessage, ex);
        }
    }
}
