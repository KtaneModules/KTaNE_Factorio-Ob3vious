
using System;
using System.Collections.Generic;
using System.Linq;

public class FactoryReceptacleStation : FactoryStation
{
    Action<AssemblyMaterial> _feedback;

    public AssemblyMaterial HeldItem { get; set; }

    public FactoryReceptacleStation(FactoryField field, int[] coordinate, Action<AssemblyMaterial> feedback) : base(field, new List<int[]> { coordinate })
    {
        _feedback = feedback;
    }

    public void TrySubmit()
    {
        if (HeldItem == null)
            return;
        _feedback(HeldItem);
        HeldItem = null;
    }
}