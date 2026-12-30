using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SoloDnDVTT.Domain;
using SoloDnDVTT.Domain.Entities;
using SoloDnDVTT.Domain.Repositories;
using SoloDnDVTT.Infrastructure;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureAppConfiguration(cfg => cfg.AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["MongoDb:ConnectionString"] = "mongodb://localhost:27017/",
        ["MongoDb:DatabaseName"] = "SoloDnDVTT"
    }))
    .ConfigureServices((_, services) =>
    {
        services.AddDomainServices();
        services.AddInfrastructure(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["MongoDb:ConnectionString"] = "mongodb://localhost:27017/",
            ["MongoDb:DatabaseName"] = "SoloDnDVTT"
        }).Build());
    })
    .Build();

using var scope = host.Services.CreateScope();
var sp = scope.ServiceProvider;
var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbSmoke");

var seeder = sp.GetRequiredService<DataSeeder>();
await seeder.SeedAsync();
await seeder.SeedAsync(); // idempotency check: second run must be a no-op

var campaigns = sp.GetRequiredService<ICampaignRepository>();
var adventures = sp.GetRequiredService<IAdventureRepository>();
var monsters = sp.GetRequiredService<IMonsterRepository>();
var npcs = sp.GetRequiredService<INpcRepository>();
var spells = sp.GetRequiredService<ISpellRepository>();
var items = sp.GetRequiredService<IItemRepository>();

Console.WriteLine($"campaigns:   {(await campaigns.GetAllAsync()).Count}");
Console.WriteLine($"adventures:  {(await adventures.GetAllAsync()).Count}");
Console.WriteLine($"monsters:    {(await monsters.GetAllAsync()).Count}");
Console.WriteLine($"npcs:        {(await npcs.GetAllAsync()).Count}");
Console.WriteLine($"spells:      {(await spells.GetAllAsync()).Count}");
Console.WriteLine($"items:       {(await items.GetAllAsync()).Count}");

// Graph integrity: every transition target and StartNodeId must resolve.
var problems = new List<string>();
foreach (var adv in await adventures.GetAllAsync())
{
    var ids = adv.Nodes.Select(n => n.Id).ToHashSet();
    if (!ids.Contains(adv.StartNodeId))
        problems.Add($"'{adv.Name}': StartNodeId '{adv.StartNodeId}' not found");
    foreach (var node in adv.Nodes)
        foreach (var action in node.Actions)
            foreach (var t in action.Transitions)
                if (!string.IsNullOrEmpty(t.NextNodeId) && !ids.Contains(t.NextNodeId))
                    problems.Add($"'{adv.Name}' node '{node.Id}' action '{action.Id}': target '{t.NextNodeId}' not found");
}

// Every SpawnMonsterIds / GiveItemIds reference must exist.
foreach (var adv in await adventures.GetAllAsync())
    foreach (var node in adv.Nodes)
    {
        foreach (var mid in node.SpawnMonsterIds)
            if (await monsters.GetByIdAsync(mid) is null)
                problems.Add($"'{adv.Name}' node '{node.Id}': monster '{mid}' not found");
        foreach (var action in node.Actions)
            foreach (var t in action.Transitions)
                foreach (var iid in t.Effect?.GiveItemIds ?? [])
                    if (await items.GetByIdAsync(iid) is null)
                        problems.Add($"'{adv.Name}' node '{node.Id}' action '{action.Id}': item '{iid}' not found");
    }

if (problems.Count > 0)
{
    foreach (var p in problems) Console.WriteLine($"PROBLEM: {p}");
    return 1;
}

Console.WriteLine("Graph integrity: OK");
return 0;