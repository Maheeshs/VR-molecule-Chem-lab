using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class AtomButton : XRBaseInteractable
{
    [Header("Atom Prefab")]
    public GameObject atomPrefab;
    public Transform spawnPoint;

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        SpawnAtom();
    }

    void SpawnAtom()
    {
        if (atomPrefab != null && spawnPoint != null)
        {
            Instantiate(atomPrefab, spawnPoint.position, Quaternion.identity);
        }
    }
}
