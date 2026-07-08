namespace POS.Application.Services;

// Describes how to fabricate realistic products for one kind of category:
// a pool of base product names, size/flavor variants to combine with them
// for extra uniqueness headroom, and plausible price/stock ranges.
public record ProductArchetype(
    string[] BaseNames,
    string[] Variants,
    decimal MinPrice,
    decimal MaxPrice,
    decimal MinMargin,
    decimal MaxMargin,
    int MinStock,
    int MaxStock,
    int MinReorder,
    int MaxReorder);

public static class ProductArchetypeCatalog
{
    // Categories the seeder ensures exist so there's enough breadth to reach
    // a 200-500 product total while keeping each category within 20-50.
    public static readonly string[] StandardCategories =
        ["Beverages", "Snacks", "Dairy", "Bakery", "Personal Care", "Household", "Frozen Foods"];

    public static readonly ProductArchetype Beverages = new(
        BaseNames: ["Coca-Cola", "Pepsi", "Sprite", "Fanta", "Mountain Dew", "7Up", "Mineral Water",
            "Soda Water", "Energy Drink", "Iced Tea", "Orange Juice", "Apple Juice", "Lemonade",
            "Ginger Beer", "Tonic Water", "Root Beer", "Grape Soda", "Coconut Water"],
        Variants: ["250ml", "330ml", "500ml", "1L", "1.5L", "2L", "Can", "Bottle", "6-Pack"],
        MinPrice: 0.5m, MaxPrice: 3.5m, MinMargin: 0.20m, MaxMargin: 0.35m,
        MinStock: 50, MaxStock: 500, MinReorder: 20, MaxReorder: 50);

    public static readonly ProductArchetype Snacks = new(
        BaseNames: ["Potato Chips", "Cheese Puffs", "Tortilla Chips", "Popcorn", "Pretzels",
            "Biscuits", "Crackers", "Chocolate Bar", "Candy", "Gummy Bears", "Peanuts",
            "Cashew Nuts", "Trail Mix", "Wafer Bar", "Corn Chips"],
        Variants: ["Small Pack", "Family Pack", "50g", "100g", "200g", "Original", "Spicy",
            "BBQ Flavor", "Salted", "Sweet"],
        MinPrice: 0.5m, MaxPrice: 5m, MinMargin: 0.25m, MaxMargin: 0.40m,
        MinStock: 40, MaxStock: 400, MinReorder: 15, MaxReorder: 40);

    public static readonly ProductArchetype Dairy = new(
        BaseNames: ["Full Cream Milk", "Low Fat Milk", "Cheddar Cheese", "Mozzarella Cheese",
            "Butter", "Yogurt", "Greek Yogurt", "Cream Cheese", "Sour Cream", "Whipped Cream",
            "Condensed Milk", "Evaporated Milk"],
        Variants: ["500ml", "1L", "200g", "250g", "500g", "Plain", "Strawberry", "Vanilla"],
        MinPrice: 1m, MaxPrice: 8m, MinMargin: 0.20m, MaxMargin: 0.30m,
        MinStock: 20, MaxStock: 200, MinReorder: 10, MaxReorder: 30);

    public static readonly ProductArchetype Bakery = new(
        BaseNames: ["White Bread", "Whole Wheat Bread", "Burger Bun", "Hot Dog Bun", "Croissant",
            "Chocolate Cake", "Vanilla Cake", "Donut", "Muffin", "Baguette", "Dinner Roll", "Cupcake"],
        Variants: ["Small", "Large", "6-Pack", "12-Pack", "Family Size"],
        MinPrice: 1m, MaxPrice: 12m, MinMargin: 0.15m, MaxMargin: 0.30m,
        MinStock: 10, MaxStock: 100, MinReorder: 5, MaxReorder: 20);

    public static readonly ProductArchetype PersonalCare = new(
        BaseNames: ["Shampoo", "Conditioner", "Body Soap", "Hand Soap", "Toothpaste", "Toothbrush",
            "Deodorant", "Body Lotion", "Shaving Cream", "Razor", "Hair Gel", "Baby Wipes"],
        Variants: ["100ml", "250ml", "400ml", "Travel Size", "Family Pack"],
        MinPrice: 1m, MaxPrice: 10m, MinMargin: 0.25m, MaxMargin: 0.40m,
        MinStock: 30, MaxStock: 250, MinReorder: 10, MaxReorder: 30);

    public static readonly ProductArchetype Household = new(
        BaseNames: ["Laundry Detergent", "Dish Washing Liquid", "Fabric Softener", "Toilet Cleaner",
            "Glass Cleaner", "Floor Cleaner", "Tissue Paper", "Paper Towel", "Trash Bags",
            "Air Freshener", "Bleach", "Sponge"],
        Variants: ["500ml", "1L", "2L", "Pack of 2", "Pack of 4", "Pack of 6"],
        MinPrice: 1m, MaxPrice: 15m, MinMargin: 0.20m, MaxMargin: 0.35m,
        MinStock: 20, MaxStock: 200, MinReorder: 10, MaxReorder: 30);

    public static readonly ProductArchetype FrozenFoods = new(
        BaseNames: ["Chicken Sausages", "Beef Sausages", "Chicken Nuggets", "Fish Fingers",
            "Vanilla Ice Cream", "Chocolate Ice Cream", "Strawberry Ice Cream", "Frozen Pizza",
            "Frozen Fries", "Frozen Vegetables", "Meat Patties", "Spring Rolls"],
        Variants: ["250g", "500g", "1kg", "Family Pack", "Party Size"],
        MinPrice: 2m, MaxPrice: 15m, MinMargin: 0.20m, MaxMargin: 0.30m,
        MinStock: 15, MaxStock: 150, MinReorder: 5, MaxReorder: 25);

    public static readonly ProductArchetype Electronics = new(
        BaseNames: ["Wireless Mouse", "USB Keyboard", "HDMI Cable", "USB-C Hub", "Laptop Stand",
            "Webcam", "Bluetooth Speaker", "Power Bank", "Phone Charger", "Flash Drive",
            "External Hard Drive", "Gaming Headset", "Monitor Stand", "Mouse Pad", "Cable Organizer"],
        Variants: ["Basic", "Pro", "Wireless", "RGB", "Compact", "2m", "3m", "64GB", "128GB", "256GB"],
        MinPrice: 5m, MaxPrice: 150m, MinMargin: 0.25m, MaxMargin: 0.45m,
        MinStock: 10, MaxStock: 100, MinReorder: 5, MaxReorder: 20);

    public static readonly ProductArchetype Pharmacy = new(
        BaseNames: ["Paracetamol", "Ibuprofen", "Aspirin", "Cough Syrup", "Antiseptic Cream", "Bandages",
            "Hand Sanitizer", "Vitamin C Tablets", "Multivitamins", "Allergy Relief Tablets",
            "Antacid Tablets", "Cold & Flu Tablets", "Digital Thermometer", "First Aid Kit", "Face Masks"],
        Variants: ["10 Tablets", "20 Tablets", "50 Tablets", "100ml", "250ml", "Pack of 5", "Pack of 10", "Box"],
        MinPrice: 1m, MaxPrice: 20m, MinMargin: 0.20m, MaxMargin: 0.35m,
        MinStock: 20, MaxStock: 200, MinReorder: 10, MaxReorder: 30);

    // Category-name-driven fallback for anything that doesn't match a known archetype above.
    public static ProductArchetype Generic(string categoryName) => new(
        BaseNames: new[] { "Standard", "Premium", "Economy", "Deluxe", "Value Pack", "Family Size",
                "Mini", "Jumbo", "Classic", "Select" }
            .Select(adj => $"{adj} {categoryName}").ToArray(),
        Variants: ["Type A", "Type B", "Type C", "Type D", "Type E", "Type F"],
        MinPrice: 2m, MaxPrice: 50m, MinMargin: 0.20m, MaxMargin: 0.35m,
        MinStock: 10, MaxStock: 150, MinReorder: 5, MaxReorder: 30);

    public static ProductArchetype Resolve(string categoryName)
    {
        var name = categoryName.ToLowerInvariant();
        if (name.Contains("beverage") || name.Contains("drink")) return Beverages;
        if (name.Contains("snack")) return Snacks;
        if (name.Contains("dairy")) return Dairy;
        if (name.Contains("bakery") || name.Contains("bread")) return Bakery;
        if (name.Contains("personal care") || name.Contains("beauty") || name.Contains("cosmetic")) return PersonalCare;
        if (name.Contains("household") || name.Contains("clean")) return Household;
        if (name.Contains("frozen")) return FrozenFoods;
        if (name.Contains("computer") || name.Contains("electronic") || name.Contains("hardware") || name.Contains("tech"))
            return Electronics;
        if (name.Contains("pharmacy") || name.Contains("medicine") || name.Contains("health"))
            return Pharmacy;
        return Generic(categoryName);
    }
}
