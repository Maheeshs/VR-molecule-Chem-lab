using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class BondManager : MonoBehaviour
{
    public static BondManager Instance;
    public MoleculeDatabase database;

    public enum BondAreaType { Collider, Sphere }
    [Header("Bond Area Settings")]
    public BondAreaType bondAreaType = BondAreaType.Collider;

    [Tooltip("If using Collider mode, assign a trigger collider here.")]
    public Collider bondAreaCollider;

    [Tooltip("If using Sphere mode, set center and radius.")]
    public Transform bondCenter;
    public float bondRadius = 1.5f;

    private List<AtomController> bondGroup = new List<AtomController>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        UIManager.Instance.InitializeUI(database);
    }

    public void AddAtomToGroup(AtomController atom)
    {
        if (atom == null) return;

        // Only add atom if it's inside the bond area
        if (!IsInsideBondArea(atom.transform.position))
        {
            Debug.Log($"Atom {atom.atomType} at {atom.transform.position} is outside bond area, ignoring.");
            return;
        }

        if (!bondGroup.Contains(atom))
            bondGroup.Add(atom);

        TryBondGroup();
    }

    // Public helper to check if a world position is inside the configured bond area
    public bool IsInsideBondArea(Vector3 worldPos)
    {
        if (bondAreaType == BondAreaType.Collider)
        {
            if (bondAreaCollider == null)
            {
                Debug.LogWarning("Bond area collider not assigned. Defaulting to allow all positions.");
                return true;
            }

            // If collider is a trigger, use ClosestPoint to test containment
            Vector3 closest = bondAreaCollider.ClosestPoint(worldPos);
            // If the closest point equals the position, the point is inside (or on surface)
            return Vector3.Distance(closest, worldPos) < 0.0001f;
        }
        else // Sphere
        {
            if (bondCenter == null)
            {
                Debug.LogWarning("Bond center not assigned for Sphere mode. Defaulting to allow all positions.");
                return true;
            }

            return Vector3.Distance(bondCenter.position, worldPos) <= bondRadius;
        }
    }

    public void TryBondGroup()
    {
        if (bondGroup.Count == 0) return;

        // Consider only atoms that are currently inside the bond area
        var insideAtoms = bondGroup.Where(a => IsInsideBondArea(a.transform.position)).ToList();

        if (insideAtoms.Count == 0)
        {
            Debug.Log("No atoms inside bond area to attempt bonding.");
            return;
        }

        var normalizedAtoms = insideAtoms.Select(a => NormalizeAtomString(a.atomType)).ToList();
        Debug.Log($"Current bond group inside area: string.Join(\",\", normalizedAtoms)");

        var currentCounts = GetCounts(normalizedAtoms);
        Debug.Log($"Current counts: {FormatCounts(currentCounts)}");

        // First try exact matches (group exactly equals molecule)
        foreach (var molecule in database.molecules)
        {
            var molAtoms = molecule.elements.Select(e => NormalizeAtomString(e)).ToList();
            var molCounts = GetCounts(molAtoms);

            if (CountsEqual(currentCounts, molCounts) && currentCounts.Values.Sum() == insideAtoms.Count)
            {
                if (UIManager.Instance.IsDiscovered(molecule))
                {
                    Debug.Log($"{molecule.name} already discovered, skipping.");
                    // Remove consumed atoms from bondGroup (they are inside but we skip forming)
                    RemoveConsumedAtoms(insideAtoms, molCounts);
                    return;
                }

                Debug.Log($"Exact bond formed: {molecule.name} ({molecule.formula})");
                UIManager.Instance.MarkDiscovered(molecule);
                AudioManager.Instance.PlayBondSound();
                DestroyAtomsMatching(insideAtoms, molCounts);
                return;
            }
        }

        // Subset matching: find best molecule that is subset of insideAtoms
        MoleculeDatabase.Molecule bestMolecule = null;
        Dictionary<string, int> bestMolCounts = null;
        int bestMatchedAtomCount = 0;

        foreach (var molecule in database.molecules)
        {
            var molAtoms = molecule.elements.Select(e => NormalizeAtomString(e)).ToList();
            var molCounts = GetCounts(molAtoms);

            if (IsSubset(molCounts, currentCounts))
            {
                int matchedCount = molCounts.Values.Sum();
                if (matchedCount > bestMatchedAtomCount)
                {
                    bestMatchedAtomCount = matchedCount;
                    bestMolecule = molecule;
                    bestMolCounts = molCounts;
                }
            }
        }

        if (bestMolecule != null)
        {
            if (UIManager.Instance.IsDiscovered(bestMolecule))
            {
                Debug.Log($"{bestMolecule.name} already discovered, skipping.");
                return;
            }

            Debug.Log($"Subset bond formed: {bestMolecule.name} ({bestMolecule.formula}) using {bestMatchedAtomCount} atoms");
            Debug.Log($"Molecule counts used: {FormatCounts(bestMolCounts)}");
            UIManager.Instance.MarkDiscovered(bestMolecule);
            AudioManager.Instance.PlayBondSound();
            DestroyAtomsMatching(insideAtoms, bestMolCounts);
            return;
        }

        Debug.Log("No valid molecule formed yet from atoms inside the bond area.");
        AudioManager.Instance.PlayErrorSound();
    }

    // Destroy only the atoms from the provided list that match the required counts
    private void DestroyAtomsMatching(List<AtomController> candidateAtoms, Dictionary<string, int> requiredCounts)
    {
        var remaining = new Dictionary<string, int>(requiredCounts);
        var toDestroy = new List<AtomController>();

        foreach (var atom in candidateAtoms)
        {
            var key = NormalizeAtomString(atom.atomType);
            if (remaining.ContainsKey(key) && remaining[key] > 0)
            {
                toDestroy.Add(atom);
                remaining[key]--;
            }

            if (remaining.Values.All(v => v == 0)) break;
        }

        if (remaining.Values.Any(v => v > 0))
        {
            Debug.LogWarning("DestroyAtomsMatching: could not find all required atoms in candidate list despite subset check.");
            return;
        }

        foreach (var atom in toDestroy)
        {
            Destroy(atom.gameObject);
            bondGroup.Remove(atom);
        }
    }

    // If an exact match was skipped because molecule already discovered, remove consumed atoms from bondGroup
    private void RemoveConsumedAtoms(List<AtomController> candidateAtoms, Dictionary<string, int> requiredCounts)
    {
        var remaining = new Dictionary<string, int>(requiredCounts);
        var toRemove = new List<AtomController>();

        foreach (var atom in candidateAtoms)
        {
            var key = NormalizeAtomString(atom.atomType);
            if (remaining.ContainsKey(key) && remaining[key] > 0)
            {
                toRemove.Add(atom);
                remaining[key]--;
            }

            if (remaining.Values.All(v => v == 0)) break;
        }

        foreach (var atom in toRemove)
        {
            bondGroup.Remove(atom);
        }
    }

    private static string NormalizeAtomString(string s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        return s.Trim().ToUpperInvariant();
    }

    private static Dictionary<string, int> GetCounts(List<string> atoms)
    {
        return atoms
            .Where(a => !string.IsNullOrEmpty(a))
            .GroupBy(a => a)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    private static bool CountsEqual(Dictionary<string, int> a, Dictionary<string, int> b)
    {
        if (a.Count != b.Count) return false;
        foreach (var kvp in a)
        {
            if (!b.ContainsKey(kvp.Key)) return false;
            if (b[kvp.Key] != kvp.Value) return false;
        }
        return true;
    }

    private static bool IsSubset(Dictionary<string, int> subset, Dictionary<string, int> superset)
    {
        foreach (var kvp in subset)
        {
            if (!superset.ContainsKey(kvp.Key)) return false;
            if (superset[kvp.Key] < kvp.Value) return false;
        }
        return true;
    }

    private static string FormatCounts(Dictionary<string, int> counts)
    {
        return string.Join(", ", counts.Select(kvp => $"{kvp.Key}:{kvp.Value}"));
    }
}
