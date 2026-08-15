using System;
using System.Linq;
using EcsRx.Components;
using EcsRx.Components.Database;
using EcsRx.Components.Lookups;
using EcsRx.Entities;
using EcsRx.Collections.Entity;
using EcsRx.Groups;
using EcsRx.Extensions;
using EcsRx.Pools;
using EcsRx.MicroRx.Extensions;

namespace EcsRxHarness
{
    // --- Example components (discovered automatically via IComponent) ---
    public class NameComponent : IComponent
    {
        public string Name { get; set; }
    }

    public class HealthComponent : IComponent
    {
        public int CurrentHealth { get; set; }
        public int MaxHealth { get; set; }
    }

    public class IsDeadComponent : IComponent { }

    public static class Program
    {
        public static int Main()
        {
            Console.WriteLine("=== EcsRx core hello-world ===");

            // Bootstrap the core ECS object graph the way the docs describe.
            var assigner = new DefaultComponentTypeAssigner();
            var componentLookups = assigner.GenerateComponentLookups();
            var componentTypeLookup = new ComponentTypeLookup(componentLookups);
            var componentDatabase = new ComponentDatabase(componentTypeLookup);
            var idPool = new IdPool();
            var entityFactory = new DefaultEntityFactory(idPool, componentDatabase, componentTypeLookup);
            var collectionFactory = new DefaultEntityCollectionFactory(entityFactory);
            var collection = collectionFactory.Create(0);

            Console.WriteLine($"Discovered {componentLookups.Count} component type(s): " +
                              string.Join(", ", componentLookups.Keys.Select(x => x.Name)));

            // Create an entity and attach components.
            var player = collection.CreateEntity();
            player.AddComponents(
                new NameComponent { Name = "Hero" },
                new HealthComponent { CurrentHealth = 100, MaxHealth = 100 });

            var name = player.GetComponent<NameComponent>();
            var health = player.GetComponent<HealthComponent>();
            Console.WriteLine($"Created entity #{player.Id} '{name.Name}' with {health.CurrentHealth}/{health.MaxHealth} HP");

            // Reactive rule: react when the HealthComponent is removed (a "death").
            var deaths = 0;
            using var sub = player.ComponentsRemoved.Subscribe(removedTypeIds =>
            {
                var removedNames = componentTypeLookup.GetComponentTypes(removedTypeIds).Select(t => t.Name);
                Console.WriteLine($"  [reactive] entity #{player.Id} lost component(s): {string.Join(", ", removedNames)}");
                deaths++;
            });

            // Group query: does the player match "has HealthComponent"?
            var livingGroup = new Group(typeof(HealthComponent));
            Console.WriteLine($"Matches living group (has HealthComponent): {player.MatchesGroup(livingGroup)}");

            // Simulate a "CheckForDeath" system: damage, and on death swap components.
            Console.WriteLine("Applying 100 damage...");
            health.CurrentHealth -= 100;
            if (health.CurrentHealth <= 0)
            {
                player.RemoveComponent<HealthComponent>();
                player.AddComponent(new IsDeadComponent());
            }

            var deadGroup = new Group(typeof(IsDeadComponent));
            Console.WriteLine($"Matches dead group (has IsDeadComponent): {player.MatchesGroup(deadGroup)}");
            Console.WriteLine($"Still matches living group: {player.MatchesGroup(livingGroup)}");
            Console.WriteLine($"Collection now holds {collection.Count} entity(ies)");

            // Assertions so a non-zero exit code signals a broken build.
            var ok =
                componentLookups.Count >= 3 &&
                name.Name == "Hero" &&
                deaths == 1 &&
                !player.MatchesGroup(livingGroup) &&
                player.MatchesGroup(deadGroup) &&
                collection.Count == 1;

            Console.WriteLine(ok ? "\nRESULT: SUCCESS - core ECS flow works end-to-end." : "\nRESULT: FAILURE");
            return ok ? 0 : 1;
        }
    }
}
