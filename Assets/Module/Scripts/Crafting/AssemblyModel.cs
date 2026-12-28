
using UnityEngine;

public class AssemblyModel
{
    public AssemblyMaterial Material { get; private set; }

    public GameObject Model;

    public AssemblyModel(AssemblyMaterial material, GameObject model)
    {
        Model = model;
    }
}
