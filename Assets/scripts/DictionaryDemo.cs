using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Demo script showing all core Dictionary operations.
/// Attach to any GameObject to see output in Console on Play.
/// This demonstrates the DICTIONARY data structure for your college project.
/// </summary>
public class DictionaryDemo : MonoBehaviour
{
    void Start()
    {
        DemoDictionaryOperations();
    }

    void DemoDictionaryOperations()
    {
        // ===== CREATE =====
        // Dictionary<TKey, TValue> - generic: TKey = FoodOrder, TValue = int (shell reward)
        Dictionary<FoodOrder, int> menu = new Dictionary<FoodOrder, int>();

        // ===== 1. ADD - Insert key-value pairs =====
        // Method 1: Add() - throws exception if key already exists
        menu.Add(new FoodOrder(FoodColor.Red, FoodShape.Cube), 3);
        menu.Add(new FoodOrder(FoodColor.Green, FoodShape.Triangle), 5);

        // Method 2: Indexer [] - adds if new, UPDATES if exists (no exception)
        menu[new FoodOrder(FoodColor.Blue, FoodShape.Octagon)] = 8;

        // ===== 2. CONTAINS KEY - Check if key exists (O(1) hash lookup) =====
        FoodOrder searchOrder = new FoodOrder(FoodColor.Red, FoodShape.Cube);
        if (menu.ContainsKey(searchOrder))
            Debug.Log($"Found: {searchOrder} costs {menu[searchOrder]} shells");

        // ===== 3. TRY GET VALUE - Safe lookup (RECOMMENDED) =====
        // Returns bool (found?), sets 'out' parameter to value if found.
        // No exception if key missing - best practice for lookups!
        if (menu.TryGetValue(new FoodOrder(FoodColor.Green, FoodShape.Triangle), out int price))
            Debug.Log($"TryGetValue: Green Triangle = {price} shells");

        // ===== 4. UPDATE - Change value for existing key =====
        // Indexer [] overwrites existing value (or adds if new)
        menu[new FoodOrder(FoodColor.Red, FoodShape.Cube)] = 4; // price hike!
        Debug.Log($"Updated Red Cube to {menu[new FoodOrder(FoodColor.Red, FoodShape.Cube)]} shells");

        // ===== 5. REMOVE - Delete entry by key =====
        // Returns true if key was found and removed
        menu.Remove(new FoodOrder(FoodColor.Green, FoodShape.Triangle));
        Debug.Log($"After remove, count = {menu.Count}");

        // ===== 6. ITERATE KEY-VALUE PAIRS =====
        // foreach gives KeyValuePair<TKey, TValue> - access .Key and .Value
        Debug.Log("--- Full Menu ---");
        foreach (KeyValuePair<FoodOrder, int> entry in menu)
        {
            Debug.Log($"{entry.Key} -> {entry.Value} shells");
        }

        // ===== 7. ITERATE KEYS ONLY =====
        // menu.Keys returns KeyCollection - use when you only need keys
        Debug.Log("--- Orders Only ---");
        foreach (FoodOrder order in menu.Keys)
        {
            Debug.Log(order.ToString());
        }

        // ===== 8. ITERATE VALUES ONLY =====
        // menu.Values returns ValueCollection - use when you only need values
        Debug.Log("--- Prices Only ---");
        foreach (int p in menu.Values)
        {
            Debug.Log($"{p} shells");
        }

        // ===== 9. CLEAR - Remove all entries =====
        menu.Clear();
        Debug.Log($"After clear, count = {menu.Count}");

        // ===== COMMON PITFALLS (commented out) =====
        // menu[missingKey]           // throws KeyNotFoundException!
        // menu.Add(existingKey, val) // throws ArgumentException!
        // Use TryGetValue / ContainsKey / indexer [] instead.
    }
}