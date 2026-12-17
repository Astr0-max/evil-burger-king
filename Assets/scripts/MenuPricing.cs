using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A struct representing a unique food order (color + shape combination).
/// Used as the key is dictionary
public struct FoodOrder
{
    public FoodColor color;
    public FoodShape shape;

    public FoodOrder(FoodColor c, FoodShape s)
    {
        color = c;
        shape = s;
    }

 
    
    // Without these, FoodOrder  w same color+shape would be treated as diff keys

    /// <summary>
    /// Checks if two FoodOrder structs represent the same order.
    /// Called by Dictionary when checking ContainsKey, TryGetValue, etc.
   
    public override bool Equals(object obj)
    {
        if (!(obj is FoodOrder)) return false;
        FoodOrder other = (FoodOrder)obj;
        return color == other.color && shape == other.shape;
    }

    /// <summary>
    /// Computes a hash code for this FoodOrder.
    /// Dictionary uses this to quickly find the bucket where the key is stored.
    /// Good hash = combines both fields (color * prime ^ shape).
    /// </summary>
    public override int GetHashCode()
    {
        return ((int)color * 7) ^ (int)shape;
    }

    // Operator overloads let you write: if (orderA == orderB)
    public static bool operator ==(FoodOrder a, FoodOrder b)
    {
        return a.color == b.color && a.shape == b.shape;
    }

    public static bool operator !=(FoodOrder a, FoodOrder b)
    {
        return !(a == b);
    }

    
    // Debug.Log: "Red Cube", "Blue Octagon", etc.

    public override string ToString()
    {
        return $"{color} {shape}";
    }
}


/// Singleton menu system: maps FoodOrder (color+shape) -> shell reward (int).
//dictionary data

public class MenuPricing : MonoBehaviour
{
    
    /// Static singleton instance access anywhre
    
    public static MenuPricing Instance { get; private set; }

    
    ///menu combo in inspector
    /// Each entry = one food combo + how many shells pay
   
    [Header("Menu Prices (shells rewarded per order)")]
    [SerializeField] private MenuItem[] menuItems;

    
    /// THE DICTIONARY: Key = FoodOrder (color+shape), Value = shell reward (int).
   
    private Dictionary<FoodOrder, int> priceTable = new Dictionary<FoodOrder, int>();


    /// Serializable class for Inspector-friendly menu setup.
    /// Unity can show this in the Inspector because of [System.Serializable].
 
    [System.Serializable]
    public class MenuItem
    {
        public FoodColor color;       // red green or blue
        public FoodShape shape;       // cube triangle or octagon
        public int shellReward = 5;   // how many shells customer pays
    }

    
    /// Unity calls Awake once when the script loads.
    /// Sets up singleton and builds the dictionary from Inspector data.
   
    void Awake()
    {
        // SINGLETON PATTERN: Ensure only ONE MenuPricing exists in the scene
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject); // Destroy duplicate
            return;
        }
        Instance = this; // This becomes THE instance

        BuildPriceTable(); // Convert Inspector array -> Dictionary
    }

    /// <summary>
    /// Builds the Dictionary from the Inspector array.
    /// Called once in Awake, or whenever you want to refresh the menu.
    /// </summary>
    void BuildPriceTable()
    {
        priceTable.Clear(); // Start fresh

        // Loop through each Inspector entry and add to Dictionary
        foreach (var item in menuItems)
        {
            FoodOrder order = new FoodOrder(item.color, item.shape);

            // Check for duplicates (same color+shape defined twice)
            if (priceTable.ContainsKey(order))
            {
                Debug.LogWarning($"Duplicate menu entry for {order}, overwriting.");
            }

            // Dictionary indexer: adds if new, updates if exists
            priceTable[order] = item.shellReward;
        }

        // Fallback: if Inspector array is empty, use hardcoded defaults
        if (priceTable.Count == 0)
        {
            SetupDefaultMenu();
        }

        Debug.Log($"Menu loaded with {priceTable.Count} items.");
    }

 
    /// Hardcoded default menu (used if Inspector array is empty).
    /// 9 entries: 3 colors x 3 shapes, with increasing prices.

    void SetupDefaultMenu()
    {
        // Red items (cheapest)
        priceTable[new FoodOrder(FoodColor.Red, FoodShape.Cube)] = 3;
        priceTable[new FoodOrder(FoodColor.Red, FoodShape.Triangle)] = 4;
        priceTable[new FoodOrder(FoodColor.Red, FoodShape.Octagon)] = 5;

        // Green items (medium)
        priceTable[new FoodOrder(FoodColor.Green, FoodShape.Cube)] = 4;
        priceTable[new FoodOrder(FoodColor.Green, FoodShape.Triangle)] = 5;
        priceTable[new FoodOrder(FoodColor.Green, FoodShape.Octagon)] = 6;

        // Blue items (most expensive)
        priceTable[new FoodOrder(FoodColor.Blue, FoodShape.Cube)] = 5;
        priceTable[new FoodOrder(FoodColor.Blue, FoodShape.Triangle)] = 6;
        priceTable[new FoodOrder(FoodColor.Blue, FoodShape.Octagon)] = 8;
    }

    // PUBLIC API: Other scripts call these methods

    
    /// MAIN LOOKUP: Try to get shell reward for a color+shape combo.
    /// Returns true if found, false if not on menu.
    /// Uses 'out' parameter so caller gets the price without exceptions.
    
    public bool TryGetPrice(FoodColor color, FoodShape shape, out int reward)
    {
        FoodOrder order = new FoodOrder(color, shape);
        // Dictionary.TryGetValue = safe lookup, no KeyNotFoundException
        return priceTable.TryGetValue(order, out reward);
    }

    
    /// Overload: lookup using a FoodOrder struct directly.
    
    public bool TryGetPrice(FoodOrder order, out int reward)
    {
        return priceTable.TryGetValue(order, out reward);
    }

   
    /// Simpler lookup: returns price or 0 if not found.
    /// No 'out' param, but can't distinguish "0 reward" from "not on menu".
    
    public int GetPrice(FoodColor color, FoodShape shape)
    {
        if (TryGetPrice(color, shape, out int reward))
            return reward;
        return 0;
    }

    
    /// Check if a color+shape combo exists on the menu.
    /// Uses Dictionary.ContainsKey (O(1) hash lookup).
    
    public bool HasOrder(FoodColor color, FoodShape shape)
    {
        return priceTable.ContainsKey(new FoodOrder(color, shape));
    }

    
    /// Set/update price at runtime (e.g., dynamic pricing, difficulty scaling).
    /// Dictionary indexer handles both add and update automatically.
    
    public void SetPrice(FoodColor color, FoodShape shape, int reward)
    {
        priceTable[new FoodOrder(color, shape)] = Mathf.Max(0, reward);
    }

    
    /// Remove an order from the menu entirely.
    /// Dictionary.Remove returns true if key existed.
    
    public void RemoveOrder(FoodColor color, FoodShape shape)
    {
        priceTable.Remove(new FoodOrder(color, shape));
    }

    
    /// Get all orders (keys) for iteration.
    /// Returns KeyCollection - use foreach (FoodOrder order in menu.GetAllOrders())
    
    public Dictionary<FoodOrder, int>.KeyCollection GetAllOrders()
    {
        return priceTable.Keys;
    }

    
    /// Number of items on the menu.
    
    public int Count => priceTable.Count;
}