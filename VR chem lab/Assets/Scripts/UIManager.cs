using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    [Header("UI References")]
    public Transform moleculeListParent;       // World-space panel with Vertical Layout Group
    public GameObject moleculeEntryPrefab;     // Prefab: Toggle + TMP Text
    public TMP_Text inspectorNameText;         // Molecule inspector panel
    public TMP_Text inspectorFormulaText;
    public TMP_Text inspectorBondText;
    //public TMP_Text popupMessageText;          // Floating popup message

    private Dictionary<string, Toggle> moleculeToggles = new Dictionary<string, Toggle>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void InitializeUI(MoleculeDatabase database)
    {
        foreach (var molecule in database.molecules)
        {
            GameObject entry = Instantiate(moleculeEntryPrefab, moleculeListParent);
            TMP_Text label = entry.GetComponentInChildren<TMP_Text>();
            Toggle toggle = entry.GetComponentInChildren<Toggle>();

            label.text = $"{molecule.name} ({molecule.formula})";
            toggle.isOn = false;

            moleculeToggles[molecule.formula] = toggle;
        }
    }

    public void MarkDiscovered(MoleculeDatabase.Molecule molecule)
    {
        if (moleculeToggles.ContainsKey(molecule.formula))
        {
            moleculeToggles[molecule.formula].isOn = true;
            //ShowPopup($"{molecule.name} created!");
            UpdateInspector(molecule);
        }
    }

    public bool IsDiscovered(MoleculeDatabase.Molecule molecule)
    {
        return moleculeToggles.ContainsKey(molecule.formula) && moleculeToggles[molecule.formula].isOn;
    }

    public void UpdateInspector(MoleculeDatabase.Molecule molecule)
    {
        inspectorNameText.text = molecule.name;
        inspectorFormulaText.text = molecule.formula;
        inspectorBondText.text = molecule.bondType;
    }

   
}