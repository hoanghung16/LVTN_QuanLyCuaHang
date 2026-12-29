using LVTN_HoangHung.Models;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Data;

public partial class AppDbContext
{
    public DbSet<CONG_TY_TAI_CHINH> FinanceCompanies => Set<CONG_TY_TAI_CHINH>();
    public DbSet<THANH_TOAN> Payments => Set<THANH_TOAN>();

    private static void CauHinhThanhToan(ModelBuilder builder)
    {
        var company = builder.Entity<CONG_TY_TAI_CHINH>().ToTable("CONG_TY_TAI_CHINH");
        company.HasKey(x => x.ma_cttc);
        company.HasIndex(x => x.ten_cttc).IsUnique();
        company.Property(x => x.ten_cttc).HasMaxLength(200).IsConcurrencyToken();
        company.Property(x => x.so_dien_thoai).HasMaxLength(30).IsConcurrencyToken();
        company.Property(x => x.email).HasMaxLength(150).IsConcurrencyToken();
        company.Property(x => x.dia_chi).HasMaxLength(300).IsConcurrencyToken();
        company.Property(x => x.mo_ta).HasMaxLength(500).IsConcurrencyToken();
        company.Property(x => x.trang_thai).IsConcurrencyToken();

        var payment = builder.Entity<THANH_TOAN>().ToTable("THANH_TOAN", table => table.HasTrigger("TR_HS_ThanhToan_GioiHanThu"));
        payment.HasKey(x => x.ma_thanh_toan);
        payment.HasIndex(x => x.ma_hd, "IX_HS_Payment_Invoice");
        payment.HasIndex(x => x.ma_cttc, "IX_HS_Payment_Company");
        payment.HasIndex(x => x.ma_giao_dich, "UX_HS_Payment_Reference")
            .IsUnique().HasFilter("[ma_giao_dich] IS NOT NULL");
        payment.HasIndex(x => new { x.trang_thai, x.ngay_thanh_toan }, "IX_HS_Payment_Period")
            .IncludeProperties(x => new { x.so_tien, x.phuong_thuc, x.ma_cttc });
        payment.Property(x => x.so_tien).HasPrecision(18, 2);
        payment.Property(x => x.ngay_thanh_toan).HasPrecision(0);
        payment.Property(x => x.ma_giao_dich).HasMaxLength(80);
        payment.Property(x => x.ghi_chu).HasMaxLength(600);
        payment.Property(x => x.phuong_thuc).HasMaxLength(20);
        payment.Property(x => x.trang_thai).HasMaxLength(20).IsConcurrencyToken();
        payment.HasOne<HOA_DON>().WithMany(x => x.Payments).HasForeignKey(x => x.ma_hd).OnDelete(DeleteBehavior.Restrict);
        payment.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.ma_cttc).OnDelete(DeleteBehavior.Restrict);
    }
}
