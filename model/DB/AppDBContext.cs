using delibackend.Migrations;
using delibackend.model;
using delibackend.model.DB;
using Microsoft.EntityFrameworkCore;

public class AppDBContext(DbContextOptions<AppDBContext> options) : DbContext(options)
{
    
    public DbSet<DeliveryTable> Delvieries => Set<DeliveryTable>();
    public DbSet<UserTable> Users => Set<UserTable>();
    public DbSet<DriverTable> Drivers => Set<DriverTable>();
    public DbSet<DriverOfferTable> DriverOffers => Set<DriverOfferTable>();
    public DbSet<OutBoxMessageTable> OutBoxMessages => Set<OutBoxMessageTable>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
      

     modelBuilder.Entity<DriverTable>()
            .HasOne(d => d.User)
            .WithOne(u => u.Driver)
            .HasForeignKey<DriverTable>(d => d.UserId);

        modelBuilder.Entity<DeliveryTable>()
            .HasOne(d => d.Driver)
            .WithMany(o => o.Deliveries)
            .HasForeignKey(o => o.DriverId);

        modelBuilder.Entity<DriverOfferTable>()
            .HasOne(o => o.Delivery)
            .WithMany(d => d.DriverOffers)
            .HasForeignKey(o => o.DeliveryId);

        modelBuilder.Entity<DeliveryTable>()
            .HasOne(d => d.Customer)
            .WithMany()
            .HasForeignKey(d => d.CustomerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<DriverOfferTable>()
            .HasOne(o => o.Driver)
            .WithMany(d => d.DriverOffers)
            .HasForeignKey(o => o.DriverId);

        modelBuilder.Entity<DeliveryTable>()
            .Property(d => d.OrderStatus)
            .HasConversion<string>();

        modelBuilder.Entity<DriverOfferTable>()
            .Property(d => d.OfferStatus)
            .HasConversion<string>();

        modelBuilder.Entity<OutBoxMessageTable>(entity =>
        {
            entity.Property(x => x.Status).HasConversion<string>();

            entity.Property(x => x.Payload).HasColumnType("jsonb");
        });

            modelBuilder.Entity<UserTable>()
                .HasData(
                    [
                    new UserTable
                    {
                        Email ="mymail@gamil.com",
                        PhoneNumber="123123",
                        UserId=1,
                        UserName="Aung Aung",

                    },
                    new UserTable
                    {
                        Email ="lkj@gamil.com",
                        PhoneNumber="123123",
                        UserId=2,
                        UserName="Paing Aung",

                    }
                    ]
                );

            modelBuilder.Entity<DriverTable>()
                .HasData(
                    [
                    new DriverTable
                    {
                        IsAvailable = true,
                        DriverId =1,
                        UserId = 1
                    },
                    new DriverTable
                    {
                        IsAvailable = true,
                        DriverId =2,
                        UserId = 2
                    },

                    ]
                );
    }

}
