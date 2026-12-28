
using UnityEngine;

public class FactoryBeltModel : FactoryModel<FactoryBeltStation>
{
    private FactorioModule _assetSource;

    private static float[] _heights = { 0.35f, 0.55f, 0.75f };

    public AssemblyModel HeldModel { get; set; }

    private Vector3 _storedPosition;

    public FactoryBeltModel(FactoryBeltStation station, GameObject model, FactorioModule assetSource = null) : base(station, model)
    {
        _assetSource = assetSource;
    }

    public override void Update(float t)
    {
        if (HeldModel == null || Model == null)
            return;

        int height = (Station.StartTop ? 1 : 0) + (Station.EndTop ? 1 : 0);

        if (t == 0)
            _storedPosition = HeldModel.Model.transform.localPosition;

        if ((_storedPosition - (Model.transform.localPosition + new Vector3(0, _heights[height], 0))).sqrMagnitude < 0.0001f)
            t = 0;

        Vector3 midpoint = Vector3.Lerp(_storedPosition, Model.transform.localPosition + new Vector3(0, _heights[height], 0), 0.5f);
        midpoint = midpoint + new Vector3(0, _heights[Station.StartTop ? 2 : 0] - midpoint.y, 0);

        Vector3 targetPos;
        if (t < 0.5)
            targetPos = Vector3.Lerp(_storedPosition, midpoint, t * 2);
        else
            targetPos = Vector3.Lerp(midpoint, Model.transform.localPosition + new Vector3(0, _heights[height], 0), t * 2 - 1);

        HeldModel.Model.transform.localPosition = targetPos;
    }

    public void ConstructModel(AssemblyMaterial material)
    {
        HeldModel = new AssemblyModel(material, GameObject.Instantiate(_assetSource.ItemModels[material.ID], Model.transform.parent));
        foreach (MeshRenderer renderer in HeldModel.Model.GetComponentsInChildren<MeshRenderer>())
            renderer.enabled = true;

        Update(1);
        Update(0);
    }

    public override void Destroy()
    {
        base.Destroy();
        if (HeldModel != null)
            GameObject.Destroy(HeldModel.Model);
    }
}
