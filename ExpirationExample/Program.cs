using StackExchange.Redis;

var redis = ConnectionMultiplexer.Connect("localhost");

var db = redis.GetDatabase();

string key = "absolute-key";
string value = "This is an absolute expiration item.";

// Store the cached item with ad expiration of 1 minute 
await db.StringSetAsync(key, value);
db.KeyExpire(key,TimeSpan.FromMinutes(1));

//Retrieve and display the cached item
Console.WriteLine($"Cached Value: {await db.StringGetAsync(key)}");

//Delay for 1 minute to check expiration
await Task.Delay(61000);

//Check if the ite is still in the cache
Console.WriteLine($"Cached Value after expiration: {await db.StringGetAsync(key)}"); //Should be null


// Silding expiration logic
string slidingKey = "sliding-key";
string slidingValue = "This is a sliding expiration item.";

//Store the cache item with an initial expiration of 30 seconds
await db.StringSetAsync(slidingKey, slidingValue,TimeSpan.FromSeconds(30));

for(int i =0; i < 3; i++)
{
    //Get the cached item as RedisValue and check for null
    RedisValue cachedValue = await db.StringGetAsync(slidingKey);

    if (!cachedValue.IsNullOrEmpty)
    {
        Console.WriteLine($"Accessed {i+1}: Cached Value: {cachedValue}");

        //Reset the expiration time to 30 seconds
        db.KeyExpire(slidingKey,TimeSpan.FromSeconds(30));
    }
    else
    {
        Console.WriteLine($"Access {i + 1}: Key '{slidingKey}' does not exist.");
        break; //Exit the loop if the key no longer exists
    }

    await Task.Delay(10000); //Wait for 10 seconds before the next access
}

//Final delay to allow the item to expire
await Task.Delay(31000);//Wait for 31 seconds to exceed expiration window

//Verify the item has expired
RedisValue finalValue = await db.StringGetAsync(slidingKey);


//Dependent Expiration
string parentKey = "product";
string childKey = "inventory";

//Set the parent and child keys
await db.StringSetAsync(parentKey, "Product data");
await db.StringSetAsync(childKey, "Inventory data");

Console.WriteLine($"\nInitial Cache State:");
Console.WriteLine($"Parent Key: {await db.StringGetAsync(parentKey)}");
Console.WriteLine($"Child Key: {await db.StringGetAsync(childKey)}");

//Simulate parent update
Console.WriteLine($"\nUpdating parent entry...");
await db.StringSetAsync(parentKey, "Updated Product data");

//Invalidate the child entry when the parent is updated
if(await db.StringGetAsync(parentKey) == "Updated Product data")
{
    Console.WriteLine("Parent updated. Expiring dependent Child entry...");
    await db.KeyDeleteAsync(childKey);
}

//Display the final state of the cache
Console.WriteLine($"\nFinal Cache State:");
Console.WriteLine($"Parent Key: {await db.StringGetAsync(parentKey)}");
Console.WriteLine($"Child Key: {await db.StringGetAsync(childKey)}"); //Should be null