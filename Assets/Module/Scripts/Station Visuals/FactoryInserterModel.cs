
using UnityEngine;

public class FactoryInserterModel : FactoryModel<FactoryInserterStation>
{
    private static float _radius = 0.85f;
    private static float _altitude = 0.48f;

    public AssemblyModel HeldModel { get; set; }


    private int _storedAngle;

    public FactoryInserterModel(FactoryInserterStation station, GameObject model) : base(station, model)
    {
        _storedAngle = station.Direction;
    }

    public override void Update(float t)
    {
        int targetAngle = (Station.Direction + (Station.Releasing ? 2 : 0)) % 4;
        if (t == 1)
            _storedAngle = targetAngle;

        int angleDiff = (targetAngle - _storedAngle + 4) % 4;

        float angle = (_storedAngle + angleDiff * t) * 90;
        Model.transform.localEulerAngles = new Vector3(0, angle, 0);

        if (HeldModel == null)
            return;

        HeldModel.Model.transform.localPosition = Model.transform.localPosition + new Vector3(-Mathf.Sin(angle * Mathf.PI / 180) * _radius, _altitude, -Mathf.Cos(angle * Mathf.PI / 180) * _radius);
    }

    public override void Destroy()
    {
        base.Destroy();
        if (HeldModel != null)
            GameObject.Destroy(HeldModel.Model);
    }
}