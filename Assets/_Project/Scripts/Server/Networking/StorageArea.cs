using System.Collections.Generic;
using UnityEngine;
 
public sealed class StorageArea : MonoBehaviour
{
    [Tooltip("Size of the box in metres, centred on this object and turned with it.")]
    [SerializeField] private Vector3 _size = new Vector3(2.5f, 2f, 5f);
 
    private static readonly Collider[] s_hits = new Collider[128];
 
    public int CollectExplosives(List<WorldItem> items, List<ItemSourceBox> boxes)
    {
        items.Clear();
        boxes.Clear();
        int slots = 0;
 
        Physics.SyncTransforms();   
        int count = Physics.OverlapBoxNonAlloc(transform.position, _size * 0.5f, s_hits, transform.rotation, ~0, QueryTriggerInteraction.Collide);
 
        for (int i = 0; i < count; i++)
        {
            Collider hit = s_hits[i];
 
            WorldItem item = hit.GetComponentInParent<WorldItem>();
            if (item != null)
            {
                if (!item.IsFlying && IsExplosive(item.Definition) && !items.Contains(item))
                {
                    items.Add(item);
                    slots++;
                }
                continue;
            }
 
            ItemSourceBox box = hit.GetComponentInParent<ItemSourceBox>();
            if (box != null && IsExplosive(box.Item) && !boxes.Contains(box))
            {
                boxes.Add(box);
                slots += box.StorageSlots;
            }
        }
 
        return slots;
    }
 
    private static bool IsExplosive(ItemDefinition item) => item != null && item.ExplosiveWhenStored;
 
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, _size);
    }
}