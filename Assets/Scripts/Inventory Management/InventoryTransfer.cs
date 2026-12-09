using UnityEngine;

public static class InventoryTransfer
{
    public static bool Move(InventorySlotUI from, InventorySlotUI to)
    {
        Debug.Log("INVENTORY TRANSFER - Move called");
        GameObject a = from.Container.GetItem(from.Index);
        GameObject b = to.Container.GetItem(to.Index);
        if (a == null) return false;

        if (!to.Container.CanAccept(a)) return false;
        if (b != null && !from.Container.CanAccept(b)) return false;   // swap must be legal both ways

        from.Container.SetItem(from.Index, b);   // b may be null (plain move)
        to.Container.SetItem(to.Index, a);
        return true;
    }

    public static bool MoveToFirstFreeSlot(IItemContainer from, int fromIndex, IItemContainer to)
    {
        if (from == null || to == null) return false;

        GameObject item = from.GetItem(fromIndex);
        if (item == null || !to.CanAccept(item)) return false;

        for (int i = 0; i < to.Size; i++)
        {
            if (to.GetItem(i) != null) continue;

            from.SetItem(fromIndex, null);
            to.SetItem(i, item);
            return true;
        }
        return false;
    }
}