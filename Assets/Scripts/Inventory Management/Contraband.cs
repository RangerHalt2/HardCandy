public interface IContraband
{
    public bool IsContraband { get; }
}

public static class Contraband
{
    public static bool IsContraband(UnityEngine.GameObject item)
    {
        if (item == null) return false;

        foreach (IContraband marker in item.GetComponents<IContraband>())
        {
            if (marker.IsContraband) return true;
        }
        return false;
    }
}
