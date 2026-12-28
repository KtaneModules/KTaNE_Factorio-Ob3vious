using System;
using System.Collections.Generic;

public abstract class FactoryStation
{
    public List<int[]> OccupiedCoordinates { get; private set; }
    public FactoryField Field;

    public Action OnAdd = () => { };
    public Action OnRemove = () => { };

    public FactoryStation(FactoryField field, List<int[]> occupiedCoordinates)
    {
        OccupiedCoordinates = occupiedCoordinates;
        Field = field;
    }
}
