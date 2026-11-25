using System.Collections.Generic;

public static class EnemyRegistry
{
    public static readonly List<Enemy> All = new List<Enemy>();

    public static void Add(Enemy enemy)
    {
        if (!All.Contains(enemy))
            All.Add(enemy);
    }

    public static void Remove(Enemy enemy)
    {
        All.Remove(enemy);
    }
}