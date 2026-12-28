using System.Collections.Generic;
using System.Linq;
using UnityEngine;
public class FactoryAssemblyModel : FactoryModel<FactoryAssemblyStation>
{
    private FactorioModule _assetSource;

    public AssemblyModel HeldModel { get; set; }

    public FactoryAssemblyModel(FactoryAssemblyStation station, GameObject model, FactorioModule assetSource) : base(station, model)
    {
        _assetSource = assetSource;
    }

    public override void Update(float t)
    {
        List<int> lights = Station.HeldItems.Select(x => x != null ? 1 : 0).ToList();
        for (int i = 0; i < lights.Count; i++)
        {
            Model.transform.GetChild(0).GetChild(new int[] { 2, 1, 0 }[i]).GetChild(0).GetComponent<MeshRenderer>().material = _assetSource.MeshMaterials[lights[i]];
        }
    }

    public void ConstructModel(AssemblyMaterial material)
    {
        HeldModel = new AssemblyModel(material, GameObject.Instantiate(_assetSource.ItemModels[material.ID], Model.transform.parent));
        HeldModel.Model.transform.localPosition = Model.transform.localPosition;

        if (material is AssemblyModuleMaterial)
        {
            AssemblyModuleMaterial moduleMaterial = (AssemblyModuleMaterial)material;

            for (int i = 0; i < moduleMaterial.Parts.Count; i++)
            {
                AssemblyMaterial part = moduleMaterial.Parts[i];
                GameObject partObject = GameObject.Instantiate(_assetSource.ItemModels[part.ID], HeldModel.Model.transform);
                partObject.transform.localScale = Vector3.one / 2.5f;
                partObject.transform.localPosition = new Vector3[] { new Vector3(-1f, 0, 1f), new Vector3(-1f, 0, -1f), new Vector3(1f, 0, -1f) }[i] * 0.15f + new Vector3(0, 0.045f, 0);
            }
        }

        foreach (MeshRenderer renderer in HeldModel.Model.GetComponentsInChildren<MeshRenderer>())
            renderer.enabled = true;
    }

    public override void Destroy()
    {
        base.Destroy();
        if (HeldModel != null)
            GameObject.Destroy(HeldModel.Model);
    }
}
