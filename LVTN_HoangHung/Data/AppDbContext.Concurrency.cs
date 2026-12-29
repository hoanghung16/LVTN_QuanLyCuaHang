using LVTN_HoangHung.Models;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Data;

public partial class AppDbContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        CatalogConcurrency.CauHinhKiemTraDongThoi(modelBuilder);
        CauHinhThanhToan(modelBuilder);
        CauHinhTaiKhoan(modelBuilder);
        modelBuilder.Entity<KHACH_HANG>().HasIndex(x => x.so_dien_thoai)
            .HasDatabaseName("UX_KHACH_HANG_SDT").IsUnique().HasFilter("[so_dien_thoai] IS NOT NULL");
        modelBuilder.Entity<SAN_PHAM>().HasIndex(x => new { x.thuong_hieu, x.ma_danh_muc, x.ten_sp })
            .HasDatabaseName("UX_SAN_PHAM_Ten").IsUnique().HasFilter(null);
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
