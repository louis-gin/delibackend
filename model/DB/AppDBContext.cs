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
                Email = "mymail@gamil.com",
                PhoneNumber = "123123",
                UserId = 1,
                UserName = "Aung Aung",
            },
            new UserTable
            {
                Email = "lkj@gamil.com",
                PhoneNumber = "123123",
                UserId = 2,
                UserName = "Paing Aung",
            },
            new UserTable
            {
                Email = "kyawkyaw@gmail.com",
                PhoneNumber = "09451234503",
                UserId = 3,
                UserName = "Kyaw Kyaw",
            },
            new UserTable
            {
                Email = "thiha@gmail.com",
                PhoneNumber = "09451234504",
                UserId = 4,
                UserName = "Thiha Zaw",
            },
            new UserTable
            {
                Email = "minkhant@gmail.com",
                PhoneNumber = "09451234505",
                UserId = 5,
                UserName = "Min Khant",
            },
            new UserTable
            {
                Email = "zawlin@gmail.com",
                PhoneNumber = "09451234506",
                UserId = 6,
                UserName = "Zaw Lin",
            },
            new UserTable
            {
                Email = "htetlin@gmail.com",
                PhoneNumber = "09451234507",
                UserId = 7,
                UserName = "Htet Lin",
            },
            new UserTable
            {
                Email = "yehtut@gmail.com",
                PhoneNumber = "09451234508",
                UserId = 8,
                UserName = "Ye Htut",
            },
            new UserTable
            {
                Email = "myoko@gmail.com",
                PhoneNumber = "09451234509",
                UserId = 9,
                UserName = "Myo Ko",
            },
            new UserTable
            {
                Email = "nainglin@gmail.com",
                PhoneNumber = "09451234510",
                UserId = 10,
                UserName = "Naing Lin",
            },
            new UserTable
            {
                Email = "aungmyo@gmail.com",
                PhoneNumber = "09451234511",
                UserId = 11,
                UserName = "Aung Myo",
            },
            new UserTable
            {
                Email = "kaungset@gmail.com",
                PhoneNumber = "09451234512",
                UserId = 12,
                UserName = "Kaung Set",
            }
                    ]
                );

            modelBuilder.Entity<DriverTable>()
                .HasData(
                    [
                   new DriverTable
            {
                IsAvailable = true,
                DriverId = 1,
                UserId = 1,
                Latitude = 16.889725295637138,
                Longitude = 96.1974307910104,
                OnlineStatus = false
            },
            new DriverTable
            {
                IsAvailable = true,
                DriverId = 2,
                UserId = 2,
                Latitude = 16.889025295637138,
                Longitude = 96.1901307910104,
                OnlineStatus = true
            },
            new DriverTable
            {
                IsAvailable = true,
                DriverId = 3,
                UserId = 3,
                Latitude = 16.891240,
                Longitude = 96.195120
                ,OnlineStatus = true
            },
            new DriverTable
            {
                IsAvailable = true,
                DriverId = 4,
                UserId = 4,
                Latitude = 16.887850,
                Longitude = 96.199310
                ,OnlineStatus = true

            },
            new DriverTable
            {
                IsAvailable = true,
                DriverId = 5,
                UserId = 5,
                Latitude = 16.893410,
                Longitude = 96.192480
                ,OnlineStatus = false
            },
            new DriverTable
            {
                IsAvailable = true,
                DriverId = 6,
                UserId = 6,
                Latitude = 16.885620,
                Longitude = 96.194750
                ,OnlineStatus = false
            },
            new DriverTable
            {
                IsAvailable = true,
                DriverId = 7,
                UserId = 7,
                Latitude = 16.890890,
                Longitude = 96.201640
                ,OnlineStatus = true
            },
            new DriverTable
            {
                IsAvailable = true,
                DriverId = 8,
                UserId = 8,
                Latitude = 16.886410,
                Longitude = 96.188920
                ,OnlineStatus = true
            },
            new DriverTable
            {
                IsAvailable = true,
                DriverId = 9,
                UserId = 9,
                Latitude = 16.895120,
                Longitude = 96.198230
                ,OnlineStatus = false
            },
            new DriverTable
            {
                IsAvailable = true,
                DriverId = 10,
                UserId = 10,
                Latitude = 16.883940,
                Longitude = 96.196810
                ,OnlineStatus = false
            },
            new DriverTable
            {
                IsAvailable = true,
                DriverId = 11,
                UserId = 11,
                Latitude = 16.892150,
                Longitude = 96.187540
                ,OnlineStatus = true
            },
            new DriverTable
            {
                IsAvailable = true,
                DriverId = 12,
                UserId = 12,
                Latitude = 16.888110,
                Longitude = 96.203890
                ,OnlineStatus = true
            }
                    ]
                );
    }

}
