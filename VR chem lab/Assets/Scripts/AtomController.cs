using UnityEngine;

public class AtomController : MonoBehaviour
{
    public string atomType;

    private void OnCollisionEnter(Collision collision)
    {
        AtomController other = collision.gameObject.GetComponent<AtomController>();
        if (other != null)
        {
            BondManager.Instance.AddAtomToGroup(this);
            BondManager.Instance.AddAtomToGroup(other);
        }
    }
}
