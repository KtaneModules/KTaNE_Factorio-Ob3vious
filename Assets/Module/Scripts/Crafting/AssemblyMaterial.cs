using System.Collections.Generic;
using System.Linq;

public class AssemblyMaterial
{
    public string Name { get; private set; }

    public int ID { get; private set; }

    public AssemblyMaterial(string name, int id)
    {
        Name = name; ID = id;
    }
}

public class AssemblyModuleMaterial : AssemblyMaterial
{
    public List<AssemblyMaterial> Parts { get; private set; }

    public AssemblyModuleMaterial(int id) : base("Module", id)
    {
        Parts = new List<AssemblyMaterial>();
    }

    public AssemblyModuleMaterial AddComponent(AssemblyMaterial material)
    {
        AssemblyModuleMaterial copy = new AssemblyModuleMaterial(ID);
        copy.Parts = Parts.Concat(new AssemblyMaterial[] { material }).ToList();
        return copy;
    }
}