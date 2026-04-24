using UnityEngine;
using System.Collections.Generic;


[CreateAssetMenu(fileName = "MoleculeDatabase", menuName = "ChemLab/MoleculeDatabase")]
public class MoleculeDatabase : ScriptableObject
{
    [System.Serializable]
    public class Molecule
    {
        public string name;
        public string formula;
        public List<string> elements;
        public string bondType;
        //public GameObject prefab;
    }

    public List<Molecule> molecules;
}
