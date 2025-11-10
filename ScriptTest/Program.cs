using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MongoDB.Bson;
using MongoDB.Driver;
using Bogus;

class Program
{
    // --- Configure sizes (change these) ---
    const int NUM_BUSINESSES = 50;        // e.g. 50 businesses
    const int BRANCHES_PER_BUSINESS = 3;  // 3 branches each
    const int CUISINES_PER_BRANCH = 2;
    const int CATEGORIES_PER_CUISINE = 3;
    const int MENUS_PER_CATEGORY = 2;
    const int ITEMS_PER_MENU = 20;
    const int BATCH = 1000;
    // --------------------------------------

    static Faker faker = new Faker("en");
    static readonly Dictionary<string, string[]> CityAreas = new()
    {
        ["Islamabad"] = new[] { "F-6", "F-7", "F-8", "G-10", "G-11", "Blue Area", "I-8", "Bahria Town Phase 1" },
        ["Rawalpindi"] = new[] { "Saddar", "Raja Bazar", "Chandni Chowk", "Commercial Market", "Satellite Town", "Shamsabad", "Scheme 3" },
        ["Lahore"] = new[] { "Gulberg", "DHA Phase 5", "Model Town", "Johar Town", "Garden Town", "Cantt", "Shadman", "Faisal Town" }
    };

    static async Task Main()
    {
        // City → List of Areas mapping


        var client = new MongoClient("mongodb://localhost:27017");
        var db = client.GetDatabase("ScriptTest");

        var colBusinesses = db.GetCollection<BsonDocument>("BusinessBranches");
        var colCuisines = db.GetCollection<BsonDocument>("Cuisine");
        var colCategories = db.GetCollection<BsonDocument>("Category");
        var colMenus = db.GetCollection<BsonDocument>("Menu");
        var colItems = db.GetCollection<BsonDocument>("Item");

        // Optional: clear collections before seeding
        // await colBusinesses.DeleteManyAsync(FilterDefinition<BsonDocument>.Empty);
        // await colCuisines.DeleteManyAsync(FilterDefinition<BsonDocument>.Empty);
        // await colCategories.DeleteManyAsync(FilterDefinition<BsonDocument>.Empty);
        // await colMenus.DeleteManyAsync(FilterDefinition<BsonDocument>.Empty);
        // await colItems.DeleteManyAsync(FilterDefinition<BsonDocument>.Empty);

        var random = new Random();

        var businessBuffer = new List<BsonDocument>();
        var cuisineBuffer = new List<BsonDocument>();
        var categoryBuffer = new List<BsonDocument>();
        var menuBuffer = new List<BsonDocument>();
        var itemBuffer = new List<BsonDocument>();

        string[] cuisineNames = { "Pakistani", "Chinese", "Italian", "Fast Food", "BBQ", "Desi", "Continental", "Cafe" };
        string[] categoryPool = { "Breakfast", "Lunch", "Dinner", "Side Dish", "Drinks", "Dessert", "Starter" };
        string[] displayNames = { "Regular", "Combo", "Set", "Starter", "Main", "Special" };

        for (int i = 0; i < NUM_BUSINESSES; i++)
        {
            var businessId = ObjectId.GenerateNewId();
            var businessIdStr = businessId.ToString();

            var businessDoc = new BsonDocument
            {
                { "_id", businessId },
                { "UserId", ObjectId.GenerateNewId().ToString() },
                { "BusinessName", faker.Company.CompanyName() },
                { "IsActive", true },
                { "CreatedAt", DateTime.UtcNow },
                { "BusinessType", faker.PickRandom(new[] { "Restaurant","Hotel","Cafe" }) },
                { "IsVerified", true },
                { "LogoURL", "" },
                { "HeadOfficeAddress", faker.Address.City() },
                { "HeadOfficePhone", RandomPakPhone() },
                { "RegistrationNumber", faker.Random.AlphaNumeric(8) },
                { "BusinessEmail", faker.Internet.Email() },
                { "BusinessWebsite", faker.Internet.Url() },
                { "Branches", new BsonArray() },
                { "LastUpdate", BsonNull.Value }
            };

            var branchList = new List<(string BranchId, string BusinessId)>();

            for (int b = 0; b < BRANCHES_PER_BUSINESS; b++)
            {
                var branchId = ShortId();

                // Pick city & area
                var city = CityAreas.Keys.ElementAt(random.Next(CityAreas.Count));
                var area = CityAreas[city][random.Next(CityAreas[city].Length)];

                var branchDoc = new BsonDocument
    {
        { "BranchId", branchId },
        { "BusinessId", businessIdStr },
        { "BranchUserName", faker.Internet.UserName() },
        { "City", city },
        { "Area", area },
        { "Location", $"{area}, {city}" },
        { "Phone", RandomPakPhone() },
        { "IsVerified", true },
        { "CoverImageUrl", BsonNull.Value },
        { "LastUpdate", BsonNull.Value }
    };

                ((BsonArray)businessDoc["Branches"]).Add(branchDoc);
                branchList.Add((branchId, businessIdStr));
            }

            businessBuffer.Add(businessDoc);
            if (businessBuffer.Count >= BATCH)
            {
                await colBusinesses.InsertManyAsync(businessBuffer);
                businessBuffer.Clear();
            }

            // Cuisines / Categories / Menus / Items for each branch
            foreach (var branch in branchList)
            {
                for (int ci = 0; ci < CUISINES_PER_BRANCH; ci++)
                {
                    var cuisineId = ShortId();
                    var cuisineDoc = new BsonDocument
                    {
                        { "_id", ObjectId.GenerateNewId() },
                        { "CuisineId", cuisineId },
                        { "CuisineName", faker.PickRandom(cuisineNames) },
                        { "BranchId", branch.BranchId },
                        { "IsActive", true }
                    };
                    cuisineBuffer.Add(cuisineDoc);
                    if (cuisineBuffer.Count >= BATCH)
                    {
                        await colCuisines.InsertManyAsync(cuisineBuffer);
                        cuisineBuffer.Clear();
                    }

                    for (int cat = 0; cat < CATEGORIES_PER_CUISINE; cat++)
                    {
                        var categoryId = ShortId();
                        var categoryName = faker.PickRandom(categoryPool);
                        var categoryDoc = new BsonDocument
                        {
                            { "_id", ObjectId.GenerateNewId() },
                            { "CategoryId", categoryId },
                            { "BranchId", branch.BranchId },
                            { "CuisineId", cuisineId },
                            { "CategoryName", categoryName },
                            { "IsActive", true }
                        };
                        categoryBuffer.Add(categoryDoc);
                        if (categoryBuffer.Count >= BATCH)
                        {
                            await colCategories.InsertManyAsync(categoryBuffer);
                            categoryBuffer.Clear();
                        }

                        for (int m = 0; m < MENUS_PER_CATEGORY; m++)
                        {
                            var menuId = ShortId();
                            var menuDoc = new BsonDocument
                            {
                                { "_id", ObjectId.GenerateNewId() },
                                { "MenuId", menuId },
                                { "CategoryId", categoryId },
                                { "BranchId", branch.BranchId },
                                { "Category", categoryName },
                                { "DisplayName", faker.PickRandom(displayNames) },
                                { "Order", m + 1 }
                            };
                            menuBuffer.Add(menuDoc);
                            if (menuBuffer.Count >= BATCH)
                            {
                                await colMenus.InsertManyAsync(menuBuffer);
                                menuBuffer.Clear();
                            }

                            for (int it = 0; it < ITEMS_PER_MENU; it++)
                            {
                                var itemId = ShortId();
                                var itemDoc = new BsonDocument
                                {
                                    { "_id", ObjectId.GenerateNewId() },
                                    { "ItemId", itemId },
                                    { "MenuId", menuId },
                                    { "CategoryId", categoryId },
                                    { "CuisineId", cuisineId },
                                    { "BranchId", branch.BranchId },
                                    { "ItemName", faker.Commerce.ProductName() },
                                    { "Quantity", faker.Random.Number(1, 2000).ToString() },
                                    { "Serving", $"{faker.Random.Number(1,6)} person" },
                                    { "Price", faker.Random.Number(50,2000) },
                                    { "Ingredients", BsonNull.Value },
                                    { "IsActive", true },
                                    { "LastUpdate", DateTime.UtcNow },
                                    { "IsCeliac", false },
                                    { "IsVeg", faker.Random.Bool() },
                                    { "MenuImageURL", $"https://picsum.photos/seed/{itemId}/600/400" },
                                    { "Nutrition", new BsonDocument
                                        {
                                            { "Energy", 0 },
                                            { "Fat", 0 },
                                            { "Carb", 0 },
                                            { "Fiber", 0 },
                                            { "Protein", 0 },
                                            { "Salt", 0 }
                                        }
                                    }
                                };
                                itemBuffer.Add(itemDoc);
                                if (itemBuffer.Count >= BATCH)
                                {
                                    await colItems.InsertManyAsync(itemBuffer);
                                    itemBuffer.Clear();
                                }
                            }
                        }
                    }
                }
            }
        }

        // Flush leftovers
        if (businessBuffer.Count > 0) await colBusinesses.InsertManyAsync(businessBuffer);
        if (cuisineBuffer.Count > 0) await colCuisines.InsertManyAsync(cuisineBuffer);
        if (categoryBuffer.Count > 0) await colCategories.InsertManyAsync(categoryBuffer);
        if (menuBuffer.Count > 0) await colMenus.InsertManyAsync(menuBuffer);
        if (itemBuffer.Count > 0) await colItems.InsertManyAsync(itemBuffer);

        Console.WriteLine("✅ Seeding complete!");
    }

    static string ShortId() => ObjectId.GenerateNewId().ToString()[^8..];
    static string RandomPakPhone()
    {
        var rnd = new Random();
        return "03" + rnd.Next(100000000, 999999999);
    }
}
