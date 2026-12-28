using UnityEngine;

public interface FactoryModel
{
    void Update(float t);
}

public abstract class FactoryModel<T> : FactoryModel where T : FactoryStation
{
    public T Station { get; private set; }

    public GameObject Model { get; set; }

    public FactoryModel(T station, GameObject model)
    {
        Station = station;
        Model = model;
    }

    public virtual void Destroy()
    {
        GameObject.Destroy(Model);
    }

    public abstract void Update(float t);
}
