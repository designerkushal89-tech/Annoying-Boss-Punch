using UnityEngine;

// Anything the glove can hit (enemies, buttons, ice shells, lids).
public interface IHittable
{
    void OnHit(RaycastHit hit, Vector3 impulse);
}
