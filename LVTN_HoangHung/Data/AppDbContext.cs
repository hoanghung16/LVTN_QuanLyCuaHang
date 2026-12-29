using System;
using System.Collections.Generic;
using LVTN_HoangHung.Models;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Data;

public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<ANH_SAN_PHAM> ANH_SAN_PHAMs
    {
        get; set;
    }

    public virtual DbSet<BIEN_THE_SAN_PHAM> BIEN_THE_SAN_PHAMs
    {
        get; set;
    }

    public virtual DbSet<CT_HOA_DON> CT_HOA_DONs
    {
        get; set;
    }

    public virtual DbSet<CT_KHUYEN_MAI> CT_KHUYEN_MAIs
    {
        get; set;
    }

    public virtual DbSet<CT_PHIEU_NHAP> CT_PHIEU_NHAPs
    {
        get; set;
    }

    public virtual DbSet<DANH_MUC> DANH_MUCs
    {
        get; set;
    }

    public virtual DbSet<DUNG_LUONG> DUNG_LUONGs
    {
        get; set;
    }

    public virtual DbSet<HOA_DON> HOA_DONs
    {
        get; set;
    }

    public virtual DbSet<KHACH_HANG> KHACH_HANGs
    {
        get; set;
    }

    public virtual DbSet<KHUYEN_MAI> KHUYEN_MAIs
    {
        get; set;
    }

    public virtual DbSet<MAU_SAC> MAU_SACs
    {
        get; set;
    }

    public virtual DbSet<NHA_CUNG_CAP> NHA_CUNG_CAPs
    {
        get; set;
    }

    public virtual DbSet<PHIEU_BAO_HANH> PHIEU_BAO_HANHs
    {
        get; set;
    }

    public virtual DbSet<PHIEU_NHAP> PHIEU_NHAPs
    {
        get; set;
    }

    public virtual DbSet<RAM> RAMs
    {
        get; set;
    }

    public virtual DbSet<SAN_PHAM> SAN_PHAMs
    {
        get; set;
    }

    public virtual DbSet<THIET_BI> THIET_BIs
    {
        get; set;
    }

    public virtual DbSet<THUONG_HIEU> THUONG_HIEUs
    {
        get; set;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ANH_SAN_PHAM>(entity =>
        {
            entity.HasKey(e => e.ma_anh);

            entity.ToTable("ANH_SAN_PHAM");

            entity.Property(e => e.duong_dan_anh).HasMaxLength(500);
            entity.Property(e => e.mo_ta).HasMaxLength(500);

            entity.HasOne(d => d.ma_spNavigation)
                .WithMany(p => p.ANH_SAN_PHAMs)
                .HasForeignKey(d => d.ma_sp)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ANH_SAN_PHAM_SAN_PHAM");
        });

        modelBuilder.Entity<BIEN_THE_SAN_PHAM>(entity =>
        {
            entity.HasKey(e => e.ma_bien_the);

            entity.ToTable("BIEN_THE_SAN_PHAM");

            entity.HasIndex(e => e.ma_sp, "IX_BIEN_THE_SAN_PHAM_ma_sp");

            entity.HasIndex(e => new { e.ma_sp, e.ma_mau, e.ma_dung_luong, e.ma_ram }, "UQ_BIEN_THE_SAN_PHAM").IsUnique().HasFilter(null);

            entity.Property(e => e.gia_ban).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.trang_thai)
                .HasMaxLength(30)
                .HasDefaultValue("DANG_KINH_DOANH");

            entity.HasOne(d => d.ma_dung_luongNavigation)
                .WithMany(p => p.BIEN_THE_SAN_PHAMs)
                .HasForeignKey(d => d.ma_dung_luong)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BIEN_THE_SAN_PHAM_DUNG_LUONG");

            entity.HasOne(d => d.ma_mauNavigation)
                .WithMany(p => p.BIEN_THE_SAN_PHAMs)
                .HasForeignKey(d => d.ma_mau)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BIEN_THE_SAN_PHAM_MAU_SAC");

            entity.HasOne(d => d.ma_ramNavigation)
                .WithMany(p => p.BIEN_THE_SAN_PHAMs)
                .HasForeignKey(d => d.ma_ram)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BIEN_THE_SAN_PHAM_RAM");

            entity.HasOne(d => d.ma_spNavigation)
                .WithMany(p => p.BIEN_THE_SAN_PHAMs)
                .HasForeignKey(d => d.ma_sp)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BIEN_THE_SAN_PHAM_SAN_PHAM");
        });

        modelBuilder.Entity<CT_HOA_DON>(entity =>
        {
            entity.HasKey(e => e.ma_ct_hd);

            entity.ToTable("CT_HOA_DON");

            entity.Property(e => e.don_gia_ban).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.giam_gia).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.thanh_tien)
                .HasComputedColumnSql("(CONVERT([decimal](18,2),[so_luong]*[don_gia_ban]-[giam_gia]))", true)
                .HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.ma_bien_theNavigation)
                .WithMany(p => p.CT_HOA_DONs)
                .HasForeignKey(d => d.ma_bien_the)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CT_HOA_DON_BIEN_THE");

            entity.HasOne(d => d.ma_hdNavigation)
                .WithMany(p => p.CT_HOA_DONs)
                .HasForeignKey(d => d.ma_hd)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CT_HOA_DON_HOA_DON");
        });

        modelBuilder.Entity<CT_KHUYEN_MAI>(entity =>
        {
            entity.HasKey(e => new { e.ma_km, e.ma_sp });

            entity.ToTable("CT_KHUYEN_MAI");

            entity.HasOne(d => d.ma_kmNavigation)
                .WithMany(p => p.CT_KHUYEN_MAIs)
                .HasForeignKey(d => d.ma_km)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CT_KHUYEN_MAI_KHUYEN_MAI");

            entity.HasOne(d => d.ma_spNavigation)
                .WithMany(p => p.CT_KHUYEN_MAIs)
                .HasForeignKey(d => d.ma_sp)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CT_KHUYEN_MAI_SAN_PHAM");
        });

        modelBuilder.Entity<CT_PHIEU_NHAP>(entity =>
        {
            entity.HasKey(e => e.ma_ct_pn);
            entity.HasAlternateKey(e => new { e.ma_ct_pn, e.ma_bt }).HasName("UQ_HS_Nguon_BT");

            entity.ToTable("CT_PHIEU_NHAP");

            entity.Property(e => e.don_gia_nhap).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.thanh_tien)
                .HasComputedColumnSql("(CONVERT([decimal](18,2),[so_luong]*[don_gia_nhap]))", true)
                .HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.ma_btNavigation)
                .WithMany(p => p.CT_PHIEU_NHAPs)
                .HasForeignKey(d => d.ma_bt)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CT_PHIEU_NHAP_BIEN_THE");

            entity.HasOne(d => d.ma_phieu_nhapNavigation)
                .WithMany(p => p.CT_PHIEU_NHAPs)
                .HasForeignKey(d => d.ma_phieu_nhap)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CT_PHIEU_NHAP_PHIEU_NHAP");
        });

        modelBuilder.Entity<DANH_MUC>(entity =>
        {
            entity.HasKey(e => e.ma_danh_muc);

            entity.ToTable("DANH_MUC");

            entity.HasIndex(e => e.ten_danh_muc, "UQ_DANH_MUC_ten").IsUnique();

            entity.Property(e => e.mo_ta).HasMaxLength(500);
            entity.Property(e => e.ten_danh_muc).HasMaxLength(100);
            entity.Property(e => e.trang_thai)
                .HasMaxLength(30)
                .HasDefaultValue("DANG_SU_DUNG");
        });

        modelBuilder.Entity<DUNG_LUONG>(entity =>
        {
            entity.HasKey(e => e.ma_dung_luong);

            entity.ToTable("DUNG_LUONG");

            entity.HasIndex(e => e.ten_dung_luong, "UQ_DUNG_LUONG_ten").IsUnique();

            entity.Property(e => e.ten_dung_luong).HasMaxLength(50);
        });

        modelBuilder.Entity<HOA_DON>(entity =>
        {
            entity.HasKey(e => e.ma_hd);

            entity.ToTable("HOA_DON", table => table.HasTrigger("TR_HS_HoaDon_GioiHanThu"));

            entity.HasIndex(e => new { e.ngay_lap, e.trang_thai }, "IX_HOA_DON_ngay_lap");

            entity.Property(e => e.ngay_lap)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.ngay_xac_nhan).HasPrecision(0);
            entity.Property(e => e.tong_tien).HasPrecision(18, 2).HasDefaultValue(0m);
            entity.Property(e => e.tien_giam).HasPrecision(18, 2).HasDefaultValue(0m);
            entity.Property(e => e.trang_thai)
                .HasMaxLength(30)
                .HasDefaultValue("NHAP");

            entity.HasOne(d => d.ma_khNavigation)
                .WithMany(p => p.HOA_DONs)
                .HasForeignKey(d => d.ma_kh)
                .HasConstraintName("FK_HOA_DON_KHACH_HANG");
        });

        modelBuilder.Entity<KHACH_HANG>(entity =>
        {
            entity.HasKey(e => e.ma_kh);

            entity.ToTable("KHACH_HANG");

            entity.Property(e => e.dia_chi).HasMaxLength(300);
            entity.Property(e => e.email).HasMaxLength(150);
            entity.Property(e => e.ghi_chu).HasMaxLength(500);
            entity.Property(e => e.so_dien_thoai).HasMaxLength(30);
            entity.Property(e => e.ten_kh).HasMaxLength(150);
        });

        modelBuilder.Entity<KHUYEN_MAI>(entity =>
        {
            entity.HasKey(e => e.ma_km);

            entity.ToTable("KHUYEN_MAI");

            entity.Property(e => e.ghi_chu).HasMaxLength(500);
            entity.Property(e => e.gia_tri_km).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.loai_km).HasMaxLength(30);
            entity.Property(e => e.mo_ta).HasMaxLength(500);
            entity.Property(e => e.ten_km).HasMaxLength(200);
        });

        modelBuilder.Entity<MAU_SAC>(entity =>
        {
            entity.HasKey(e => e.ma_mau);

            entity.ToTable("MAU_SAC");

            entity.HasIndex(e => e.ten_mau, "UQ_MAU_SAC_ten").IsUnique();

            entity.Property(e => e.ten_mau).HasMaxLength(50);
        });

        modelBuilder.Entity<NHA_CUNG_CAP>(entity =>
        {
            entity.HasKey(e => e.ma_ncc);

            entity.ToTable("NHA_CUNG_CAP");

            entity.Property(e => e.dia_chi).HasMaxLength(300);
            entity.Property(e => e.email).HasMaxLength(150);
            entity.Property(e => e.ghi_chu).HasMaxLength(500);
            entity.Property(e => e.so_dien_thoai).HasMaxLength(30);
            entity.Property(e => e.ten_ncc).HasMaxLength(200);
            entity.Property(e => e.trang_thai)
                .HasMaxLength(30)
                .HasDefaultValue("DANG_SU_DUNG");
        });

        modelBuilder.Entity<PHIEU_BAO_HANH>(entity =>
        {
            entity.HasKey(e => e.ma_phieu_bh);

            entity.ToTable("PHIEU_BAO_HANH");

            entity.HasIndex(e => new { e.ma_seri, e.trang_thai }, "IX_PHIEU_BAO_HANH_ma_seri");

            entity.Property(e => e.ghi_chu).HasMaxLength(500);
            entity.Property(e => e.ma_seri).HasMaxLength(100);
            entity.Property(e => e.mo_ta_loi).HasMaxLength(1000);
            entity.Property(e => e.ngay_tiep_nhan).HasDefaultValueSql("(CONVERT([date],getdate()))");
            entity.Property(e => e.noi_dung_xu_ly).HasMaxLength(1000);
            entity.Property(e => e.trang_thai)
                .HasMaxLength(30)
                .HasDefaultValue("TIEP_NHAN");

            entity.HasOne(d => d.ma_seriNavigation)
                .WithMany(p => p.PHIEU_BAO_HANHs)
                .HasForeignKey(d => d.ma_seri)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PHIEU_BAO_HANH_THIET_BI");
        });

        modelBuilder.Entity<PHIEU_NHAP>(entity =>
        {
            entity.HasKey(e => e.ma_phieu_nhap);

            entity.ToTable("PHIEU_NHAP");

            entity.HasIndex(e => new { e.ngay_nhap, e.trang_thai }, "IX_PHIEU_NHAP_ngay_nhap");

            entity.Property(e => e.ghi_chu).HasMaxLength(500);
            entity.Property(e => e.ngay_nhap).HasDefaultValueSql("(CONVERT([date],getdate()))");
            entity.Property(e => e.tong_tien).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.trang_thai)
                .HasMaxLength(30)
                .HasDefaultValue("NHAP");

            entity.HasOne(d => d.ma_nccNavigation)
                .WithMany(p => p.PHIEU_NHAPs)
                .HasForeignKey(d => d.ma_ncc)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PHIEU_NHAP_NHA_CUNG_CAP");
        });

        modelBuilder.Entity<RAM>(entity =>
        {
            entity.HasKey(e => e.ma_ram);

            entity.ToTable("RAM");

            entity.HasIndex(e => e.dung_luong_ram, "UQ_RAM_dung_luong").IsUnique();

            entity.Property(e => e.dung_luong_ram).HasMaxLength(50);
        });

        modelBuilder.Entity<SAN_PHAM>(entity =>
        {
            entity.HasKey(e => e.ma_sp);

            entity.ToTable("SAN_PHAM");

            entity.HasIndex(e => e.ten_sp, "IX_SAN_PHAM_ten_sp");

            entity.Property(e => e.mo_ta).HasMaxLength(1000);
            entity.Property(e => e.ten_sp).HasMaxLength(200);
            entity.Property(e => e.trang_thai)
                .HasMaxLength(30)
                .HasDefaultValue("DANG_KINH_DOANH");

            entity.HasOne(d => d.ma_danh_mucNavigation)
                .WithMany(p => p.SAN_PHAMs)
                .HasForeignKey(d => d.ma_danh_muc)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SAN_PHAM_DANH_MUC");

            entity.HasOne(d => d.thuong_hieuNavigation)
                .WithMany(p => p.SAN_PHAMs)
                .HasForeignKey(d => d.thuong_hieu)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SAN_PHAM_THUONG_HIEU");
        });

        modelBuilder.Entity<THIET_BI>(entity =>
        {
            entity.HasKey(e => e.ma_seri);

            entity.ToTable("THIET_BI");

            entity.HasIndex(e => new { e.ma_bien_the, e.trang_thai }, "IX_THIET_BI_ma_bien_the_trang_thai");

            entity.Property(e => e.ma_seri).HasMaxLength(100);
            entity.Property(e => e.trang_thai)
                .HasMaxLength(30)
                .HasDefaultValue("TON_KHO");

            entity.HasOne(d => d.ma_bien_theNavigation)
                .WithMany(p => p.THIET_BIs)
                .HasForeignKey(d => d.ma_bien_the)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_THIET_BI_BIEN_THE");

            entity.HasIndex(e => new { e.ma_ct_pn, e.ma_bien_the }, "IX_HS_TB_Nguon")
                .HasFilter("[ma_ct_pn] IS NOT NULL");
            entity.HasOne(d => d.ma_ct_pnNavigation)
                .WithMany(p => p.THIET_BIs)
                .HasForeignKey(d => new { d.ma_ct_pn, d.ma_bien_the })
                .HasPrincipalKey(p => new { p.ma_ct_pn, p.ma_bt })
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_HS_TB_Nguon");

            entity.HasOne(d => d.ma_ct_hdNavigation)
                .WithMany(p => p.THIET_BIs)
                .HasForeignKey(d => d.ma_ct_hd)
                .HasConstraintName("FK_THIET_BI_CT_HOA_DON");
        });

        modelBuilder.Entity<THUONG_HIEU>(entity =>
        {
            entity.HasKey(e => e.ma_thuong_hieu);

            entity.ToTable("THUONG_HIEU");

            entity.HasIndex(e => e.ten_thuong_hieu, "UQ_THUONG_HIEU_ten").IsUnique();

            entity.Property(e => e.mo_ta).HasMaxLength(500);
            entity.Property(e => e.ten_thuong_hieu).HasMaxLength(100);
            entity.Property(e => e.trang_thai)
                .HasMaxLength(30)
                .HasDefaultValue("DANG_SU_DUNG");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
