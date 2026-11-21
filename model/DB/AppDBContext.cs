using delibackend.model.DB;
using Microsoft.EntityFrameworkCore;

public class AppDBContext(DbContextOptions<AppDBContext> options) : DbContext(options)
{
    
    public DbSet<DeliveryTable> Delvieries => Set<DeliveryTable>();
}