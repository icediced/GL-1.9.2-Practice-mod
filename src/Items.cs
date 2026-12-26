using System;
using System.Collections.Generic;
using UnityEngine;

namespace GrannyPractice
{
    internal static class Items
    {
        internal struct Entry { public int Id; public string Name; }

        // order = ids from ItemSpawn, dont move
        static readonly string[] Names =
        {
            null, "Crossbow", "Cutting pliers", "Battery", "Gasoline", "Bird seed", "Book", "Winch handle", "Car battery",
            "Car key", "Chain cutter", "Door code", "Baton", "Electric key", "Hammer", "Padlock key", "Master key",
            "Cogwheel 1", "Cogwheel 2", "Meat", "Melon", "Pepper spray", "Plank", "Playhouse key", "Remote control",
            "Robot data", "Rusty key", "Safe key", "Screwdriver", "Shotgun", "Shotgun 2", "Shotgun part 1",
            "Shotgun part 2", "Shotgun part 3", "Spark plug", "Special key", "Spider key", "Syringe", "Painting piece 1",
            "Painting piece 2", "Painting piece 3", "Painting piece 4", "Teddy", "Item 43 (text)", "Engine part",
            "Weapon key", "Vase", "Vase 2", "Vase 3", "Wheel crank", "Wooden stick", "Wrench", "Rat",
            "Freeze ornament", "Bomb ornament", "Fuse"
        };
        internal const int FreezeTrap = 1001, PoisonTrap = 1002;

        static List<Entry> all;
        internal static List<Entry> All
        {
            get
            {
                if (all != null) return all;
                all = new List<Entry>();
                for (int i = 1; i < Names.Length; i++) all.Add(new Entry { Id = i, Name = Names[i] });
                all.Add(new Entry { Id = FreezeTrap, Name = "Freeze trap" });
                all.Add(new Entry { Id = PoisonTrap, Name = "Poison trap" });
                all.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
                return all;
            }
        }

        static int stack;
        static float stackTime = -1;

        internal static void Spawn(Entry item)
        {
            try
            {
                Inventory inv = Practice.Inv;
                PickRay pick = Practice.Pick;
                if (inv == null || pick == null || inv.ItemsPrefab == null || pick.DropP == null)
                { Ui.Notify("Can't spawn items right now"); return; }

                if (stackTime != Time.time) { stackTime = Time.time; stack = 0; }
                Vector3 pos = pick.DropP.position + Vector3.up * (0.2f * (stack % 6));
                Quaternion rot = pick.DropP.rotation;
                stack++;

                if (item.Id == FreezeTrap || item.Id == PoisonTrap)
                {
                    GameObject trap = item.Id == FreezeTrap ? pick.O_FT : pick.O_PTRAP;
                    if (trap == null) { Ui.Notify(item.Name + " is not available"); return; }
                    UnityEngine.Object.Instantiate<GameObject>(trap, pos, rot).SetActive(true);
                }
                else
                {
                    GameObject go = UnityEngine.Object.Instantiate<GameObject>(inv.ItemsPrefab, pos, rot);
                    ItemSpawn spawner = go.GetComponent<ItemSpawn>();
                    if (spawner == null) { UnityEngine.Object.Destroy(go); Ui.Notify("Spawning failed: " + item.Name); return; }
                    spawner.CountItem = item.Id;
                    go.SetActive(true);
                }
                Ui.Notify("Spawned: " + item.Name);
            }
            catch (Exception e)
            {
                Plugin.L.LogError("Spawn " + item.Name + ": " + e);
                Ui.Notify("Spawning failed: " + item.Name);
            }
        }
    }
}
