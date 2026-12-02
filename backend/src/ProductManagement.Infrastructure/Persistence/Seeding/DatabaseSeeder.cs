using Microsoft.EntityFrameworkCore;
using ProductManagement.Domain.Entities.Categories;
using ProductManagement.Domain.Entities.Products;

namespace ProductManagement.Infrastructure.Persistence.Seeding;

internal sealed class DatabaseSeeder(AppDbContext dbContext) : IDatabaseSeeder
{
    private const string ElectronicsCategory = "Electronics";
    private const string OfficeEquipmentCategory = "Office Equipment";
    private const string AccessoriesCategory = "Accessories";
    private const string StorageNetworkingCategory = "Storage & Networking";

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedCategoriesAsync(cancellationToken);
        await SeedProductsAsync(cancellationToken);
    }

    private async Task SeedCategoriesAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.Categories.AnyAsync(cancellationToken))
        {
            return;
        }

        Category[] categories =
        [
            Category.Create(ElectronicsCategory, "Monitors, peripherals, and computing hardware.").Value,
            Category.Create(OfficeEquipmentCategory, "Ergonomic desks, chairs, and lighting.").Value,
            Category.Create(AccessoriesCategory, "Cables, docks, stands, and adapters.").Value,
            Category.Create(StorageNetworkingCategory, "Drives, NAS units, switches, and routers.").Value
        ];

        dbContext.Categories.AddRange(categories);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedProductsAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.Products.AnyAsync(cancellationToken))
        {
            return;
        }

        Dictionary<string, int> categoryIdsByName = await dbContext.Categories
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Name, c => c.Id, cancellationToken);

        int? ResolveCategoryId(string categoryName) =>
            categoryIdsByName.TryGetValue(categoryName, out int categoryId)
                ? categoryId
                : null;

        Product[] products =
        [
            Product.Create(
                "27-Inch 4K IPS Monitor",
                "Factory-calibrated UHD display with USB-C power delivery.",
                "MON-4K-27",
                449.99m,
                25,
                ResolveCategoryId(ElectronicsCategory)).Value,
            Product.Create(
                "Mechanical Wireless Keyboard",
                "Low-profile tactile mechanical keyboard with multi-host Bluetooth.",
                "KEY-MECH-01",
                129.00m,
                42,
                ResolveCategoryId(ElectronicsCategory)).Value,
            Product.Create(
                "Precision Wireless Mouse",
                "Ergonomic optical mouse with adjustable DPI and USB-C charging.",
                "MOU-PRO-02",
                79.50m,
                60,
                ResolveCategoryId(ElectronicsCategory)).Value,
            Product.Create(
                "Standing Desk Dual-Motor Frame",
                "Height-adjustable steel desk frame with programmable presets.",
                "DSK-STD-01",
                399.00m,
                8,
                ResolveCategoryId(OfficeEquipmentCategory)).Value,
            Product.Create(
                "Ergonomic Mesh Task Chair",
                "Lumbar-support office chair with breathable mesh backrest.",
                "CHR-ERG-05",
                329.00m,
                3,
                ResolveCategoryId(OfficeEquipmentCategory)).Value,
            Product.Create(
                "LED Monitor Light Bar",
                "Asymmetric desk lamp that reduces screen glare.",
                "LMP-BAR-01",
                54.99m,
                0,
                ResolveCategoryId(OfficeEquipmentCategory)).Value,
            Product.Create(
                "USB-C 11-in-1 Docking Station",
                "Dual-HDMI, Gigabit Ethernet, SD card reader, and 100W pass-through.",
                "DOC-USBC-11",
                89.99m,
                34,
                ResolveCategoryId(AccessoriesCategory)).Value,
            Product.Create(
                "Aluminum Laptop Stand",
                "Ventilated foldable riser compatible with 13-17 inch laptops.",
                "STD-ALU-02",
                39.95m,
                120,
                ResolveCategoryId(AccessoriesCategory)).Value,
            Product.Create(
                "2TB NVMe External SSD",
                "Rugged portable solid-state drive with 1050 MB/s read speed.",
                "SSD-NVME-2T",
                169.00m,
                18,
                ResolveCategoryId(StorageNetworkingCategory)).Value,
            Product.Create(
                "8-Port 2.5GbE Managed Switch",
                "Fanless multi-gigabit desktop network switch.",
                "NET-SW-08",
                149.00m,
                12,
                ResolveCategoryId(StorageNetworkingCategory)).Value
        ];

        dbContext.Products.AddRange(products);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
