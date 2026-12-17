using UnityEngine;

public enum FoodColor { None, Red, Green, Blue }
public enum FoodShape { Cube, Triangle, Octagon }

//put this on every food prefab (the cube, triangle and octagon)
public class FoodItem : MonoBehaviour
{
    public FoodShape shape; //set this on each food prefab

    //the color comes from the paint (ColorPlatform), so read it from the material
    public FoodColor GetColor()
    {
        Renderer r = GetComponentInChildren<Renderer>();
        if (r == null || r.sharedMaterial == null) return FoodColor.None;

        Color c = r.sharedMaterial.color;

        //closest of red green blue
        float red = ColorDistance(c, Color.red);
        float green = ColorDistance(c, Color.green);
        float blue = ColorDistance(c, Color.blue);
        float best = Mathf.Min(red, Mathf.Min(green, blue));

        //not close to any of them, so it is not cooked yet
        if (best > 0.5f) return FoodColor.None;

        if (best == red) return FoodColor.Red;
        if (best == green) return FoodColor.Green;
        return FoodColor.Blue;
    }

    float ColorDistance(Color a, Color b)
    {
        return (a.r - b.r) * (a.r - b.r) + (a.g - b.g) * (a.g - b.g) + (a.b - b.b) * (a.b - b.b);
    }
}