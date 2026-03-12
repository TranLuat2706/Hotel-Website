using System;
using Microsoft.EntityFrameworkCore;
using HotelBookingSystem.Models; // <- entities ở Models

namespace HotelBookingSystem.Data
{
    public partial class HotelDbContext : DbContext
    {
        public HotelDbContext()
        {
        }

        public HotelDbContext(DbContextOptions<HotelDbContext> options)
            : base(options)
        {
        }

        public virtual DbSet<Account> Accounts { get; set; }
        public virtual DbSet<AccountType> AccountTypes { get; set; }
        public virtual DbSet<BillInfo> BillInfos { get; set; }
        public virtual DbSet<Booking> Bookings { get; set; }
        public virtual DbSet<BookingStatus> BookingStatuses { get; set; }
        public virtual DbSet<CustomerInfo> CustomerInfos { get; set; }
        public virtual DbSet<Payment> Payments { get; set; }
        public virtual DbSet<Receptionist> Receptionists { get; set; }
        public virtual DbSet<Review> Reviews { get; set; }
        public virtual DbSet<Room> Rooms { get; set; }
        public virtual DbSet<RoomFacility> RoomFacilities { get; set; }
        public virtual DbSet<RoomImage> RoomImages { get; set; }
        public virtual DbSet<RoomType> RoomTypes { get; set; }

        // KHÔNG dùng OnConfiguring hard-code nữa – đọc từ Program.cs (Name=HotelConn)
        // protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Account>(entity =>
            {
                entity.HasKey(e => e.Username).HasName("PK__Accounts__536C85E5A8E4F5BB");
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
                entity.HasOne(d => d.AccountType)
                      .WithMany(p => p.Accounts)
                      .HasConstraintName("FK__Accounts__Accoun__3A81B327");
            });

            modelBuilder.Entity<AccountType>(entity =>
            {
                entity.HasKey(e => e.AccountTypeId).HasName("PK__AccountT__8F9585AF1CBDC1BC");
            });

            modelBuilder.Entity<BillInfo>(entity =>
            {
                entity.HasKey(e => e.BillInfoId);
                entity.HasOne(d => d.Payment)
                      .WithMany(p => p.BillInfos)
                      .HasForeignKey(d => d.PaymentId)
                      .OnDelete(DeleteBehavior.ClientSetNull);
            });

            modelBuilder.Entity<Booking>(entity =>
            {
                entity.HasKey(e => e.BookingId).HasName("PK__Bookings__73951AED1F103747");
                entity.HasOne(d => d.BookingStatus).WithMany(p => p.Bookings).HasConstraintName("FK__Bookings__Bookin__4BAC3F29");
                entity.HasOne(d => d.Receptionist).WithMany(p => p.Bookings).HasConstraintName("FK__Bookings__Recept__NEW");
                entity.HasOne(d => d.Room).WithMany(p => p.Bookings).HasConstraintName("FK__Bookings__RoomId__49C3F6B7");
                entity.HasOne(d => d.UsernameNavigation).WithMany(p => p.Bookings).HasConstraintName("FK__Bookings__Userna__4AB81AF0");
            });

            modelBuilder.Entity<BookingStatus>(entity =>
            {
                entity.HasKey(e => e.BookingStatusId).HasName("PK__BookingS__54F9C05D0DB7C701");
            });

            modelBuilder.Entity<CustomerInfo>(entity =>
            {
                entity.HasKey(e => e.CustomerInfoId).HasName("PK__Customer__C3630A8592158DC6");
                entity.HasOne(d => d.UsernameNavigation).WithMany(p => p.CustomerInfos).HasConstraintName("FK__CustomerI__Usern__3D5E1FD2");
            });

            modelBuilder.Entity<Payment>(entity =>
            {
                entity.HasKey(e => e.PaymentId).HasName("PK__Payments__9B556A380F2CF560");
                entity.Property(e => e.PaymentDate).HasDefaultValueSql("(getdate())");
                entity.HasOne(d => d.Booking).WithMany(p => p.Payments).HasConstraintName("FK__Payments__Bookin__4E88ABD4");
                entity.HasOne(d => d.Receptionist).WithMany(p => p.Payments).HasConstraintName("FK__Payments__Recept__4F7CD00D");
            });

            modelBuilder.Entity<Receptionist>(entity =>
            {
                entity.HasKey(e => e.ReceptionistId).HasName("PK__Receptio__EC7B40E1C3F2B43A");
                entity.HasOne(d => d.UsernameNavigation).WithMany(p => p.Receptionists).HasConstraintName("FK__Receptio__Usern__5812160E");
            });

            modelBuilder.Entity<Review>(entity =>
            {
                entity.HasKey(e => e.ReviewId);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
                entity.HasOne(d => d.CustomerInfo)
                      .WithMany(p => p.Reviews)
                      .HasForeignKey(d => d.CustomerInfoId)
                      .OnDelete(DeleteBehavior.ClientSetNull);
            });

            modelBuilder.Entity<Room>(entity =>
            {
                entity.HasKey(e => e.RoomId).HasName("PK__Rooms__32863939D3A4C285");
                entity.Property(e => e.IsAvailable).HasDefaultValue(true);
                entity.Property(e => e.IsUnderMaintenance).HasDefaultValue(false);
                entity.HasOne(d => d.RoomType).WithMany(p => p.Rooms).HasConstraintName("FK__Rooms__RoomTypeI__440B1D61");
                entity.HasOne(d => d.UsernameNavigation).WithMany(p => p.Rooms).HasConstraintName("FK__Rooms__Username__44FF419A");
            });

            modelBuilder.Entity<RoomFacility>(entity =>
            {
                entity.HasKey(e => e.FacilityId).HasName("PK__RoomFaci__5FB08A74C7DF6B40");
                entity.HasOne(d => d.Room).WithMany(p => p.RoomFacilities).HasConstraintName("FK__RoomFacil__RoomI__5629CD9C");
            });

            modelBuilder.Entity<RoomImage>(entity =>
            {
                entity.HasKey(e => e.RoomImageId).HasName("PK__RoomImag__9892812000BD0AB5");
                entity.Property(e => e.IsMain).HasDefaultValue(false);
                entity.HasOne(d => d.Room).WithMany(p => p.RoomImages).HasConstraintName("FK__RoomImage__RoomI__52593CB8");
            });

            modelBuilder.Entity<RoomType>(entity =>
            {
                entity.HasKey(e => e.RoomTypeId).HasName("PK__RoomType__BCC89631A573FB92");
            });

            OnModelCreatingPartial(modelBuilder);
        }

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
    }
}
