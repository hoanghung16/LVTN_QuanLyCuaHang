using LVTN_HoangHung.Models;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Data;

public partial class AppDbContext
{
    public DbSet<CHUC_VU> Roles => Set<CHUC_VU>();
    public DbSet<TAI_KHOAN> Accounts => Set<TAI_KHOAN>();

    private static void CauHinhTaiKhoan(ModelBuilder builder)
    {
        var role = builder.Entity<CHUC_VU>().ToTable("CHUC_VU");
        role.HasKey(x => x.ma_chuc_vu);
        role.Property(x => x.ma_chuc_vu).IsUnicode(false).HasMaxLength(12);
        role.Property(x => x.ten_chuc_vu).HasMaxLength(50);
        role.HasIndex(x => x.ten_chuc_vu).IsUnique();

        var account = builder.Entity<TAI_KHOAN>().ToTable("TAI_KHOAN");
        account.HasKey(x => x.ma_tk);
        account.Property(x => x.ten_dang_nhap).HasMaxLength(50).UseCollation("Latin1_General_100_CI_AS");
        account.HasIndex(x => x.ten_dang_nhap).IsUnique();
        account.Property(x => x.ho_ten).HasMaxLength(100);
        account.Property(x => x.mat_khau_hash).HasMaxLength(32);
        account.Property(x => x.mat_khau_salt).HasMaxLength(16);
        account.HasOne(x => x.ChucVu).WithMany().HasForeignKey(x => x.ma_chuc_vu).OnDelete(DeleteBehavior.Restrict);

        var invoice = builder.Entity<HOA_DON>();
        invoice.Property(x => x.ten_nguoi_ban).HasMaxLength(100);
        invoice.HasOne<TAI_KHOAN>().WithMany().HasForeignKey(x => x.ma_tk_ban).OnDelete(DeleteBehavior.Restrict);
    }
}
