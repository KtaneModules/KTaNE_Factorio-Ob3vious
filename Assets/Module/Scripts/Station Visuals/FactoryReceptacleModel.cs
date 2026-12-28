using UnityEngine;

public class FactoryReceptacleModel : FactoryModel<FactoryReceptacleStation>
{
    public FactoryReceptacleModel(FactoryReceptacleStation station, GameObject model) : base(station, model)
    {
    }

    public override void Update(float t)
    {
    }
}