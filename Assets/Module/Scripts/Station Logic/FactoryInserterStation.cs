using System.Collections.Generic;
using UnityEngine;

public class FactoryInserterStation : FactoryStation
{
    //URDL
    public int Direction { get; private set; }

    public bool Releasing { get; private set; }
    private bool _justReleased = false;

    public AssemblyMaterial HeldItem { get; set; }

    public FactoryInserterModel Model { get; set; }

    public FactoryInserterStation(FactoryField field, int[] coordinate, int direction) : base(field, new List<int[]> { coordinate })
    {
        Direction = direction;
    }

    public int[] GetFacingInputCoordinate()
    {
        switch (Direction)
        {
            case 0: return new int[] { OccupiedCoordinates[0][0], OccupiedCoordinates[0][1] - 1 };
            case 1: return new int[] { OccupiedCoordinates[0][0] - 1, OccupiedCoordinates[0][1] };
            case 2: return new int[] { OccupiedCoordinates[0][0], OccupiedCoordinates[0][1] + 1 };
            case 3: return new int[] { OccupiedCoordinates[0][0] + 1, OccupiedCoordinates[0][1] };
            default: return null;
        }
    }

    public int[] GetFacingOutputCoordinate()
    {
        switch (Direction)
        {
            case 0: return new int[] { OccupiedCoordinates[0][0], OccupiedCoordinates[0][1] + 1 };
            case 1: return new int[] { OccupiedCoordinates[0][0] + 1, OccupiedCoordinates[0][1] };
            case 2: return new int[] { OccupiedCoordinates[0][0], OccupiedCoordinates[0][1] - 1 };
            case 3: return new int[] { OccupiedCoordinates[0][0] - 1, OccupiedCoordinates[0][1] };
            default: return null;
        }
    }

    public bool TryPickup()
    {
        if (Releasing || _justReleased)
            return false;

        FactoryStation source = Field.Get(GetFacingInputCoordinate());

        if (source == null)
            return false;

        if (source is FactoryBeltStation)
        {
            FactoryBeltStation beltSource = (FactoryBeltStation)source;
            if (beltSource.StartTop || beltSource.EndTop)
                beltSource = beltSource.StackedBelt;

            if (beltSource == null)
                return false;

            if (beltSource.HeldItem == null)
                return false;

            HeldItem = beltSource.HeldItem;
            beltSource.HeldItem = null;
            Releasing = true;

            if (Model != null && beltSource.Model != null)
            {
                Model.HeldModel = beltSource.Model.HeldModel;
                beltSource.Model.HeldModel = null;
                Model.Update(0);
            }

            return true;
        }
        else if (source is FactoryAssemblyStation)
        {
            FactoryAssemblyStation assemblySource = (FactoryAssemblyStation)source;

            if (assemblySource.HeldItems[2] == null)
                return false;

            HeldItem = assemblySource.HeldItems[2];
            assemblySource.HeldItems[2] = null;
            Releasing = true;

            if (Model != null && assemblySource.Model != null)
            {
                Model.HeldModel = assemblySource.Model.HeldModel;
                assemblySource.Model.HeldModel = null;
                Model.Update(0);
            }

            return true;
        }

        return false;
    }

    public bool TryDrop()
    {
        if (Model != null)
        {
            Model.Update(1);
        }

        if (!Releasing)
        {
            _justReleased = false;
            return false;
        }

        FactoryStation target = Field.Get(GetFacingOutputCoordinate());

        if (target == null)
            return false;

        if (target is FactoryBeltStation)
        {
            FactoryBeltStation beltTarget = (FactoryBeltStation)target;
            if (beltTarget is FactoryGeneratorStation)
                return false;

            if (beltTarget.StartTop || beltTarget.EndTop)
                beltTarget = beltTarget.StackedBelt;

            if (beltTarget == null)
                return false;

            if (beltTarget.HeldItem != null)
                return false;

            beltTarget.HeldItem = HeldItem;
            HeldItem = null;
            Releasing = false;
            _justReleased = true;

            if (Model != null && beltTarget.Model != null)
            {
                beltTarget.Model.HeldModel = Model.HeldModel;
                Model.HeldModel = null;
                beltTarget.Model.Update(1);
            }

            return true;
        }
        else if (target is FactoryAssemblyStation)
        {
            FactoryAssemblyStation assemblyTarget = (FactoryAssemblyStation)target;
            if (assemblyTarget.HeldItems[2] != null)
                return false;

            int[] coordinate = GetFacingOutputCoordinate();

            int targetIndex = 0;
            if (coordinate[0] != assemblyTarget.OccupiedCoordinates[0][0] || coordinate[1] != assemblyTarget.OccupiedCoordinates[0][1])
                targetIndex = 1;

            if (assemblyTarget.HeldItems[targetIndex] != null)
                return false;

            assemblyTarget.HeldItems[targetIndex] = HeldItem;
            HeldItem = null;
            Releasing = false;
            _justReleased = true;

            if (Model != null)
            {
                GameObject.Destroy(Model.HeldModel.Model);
                Model.HeldModel = null;
            }

            return true;
        }
        else if (target is FactoryReceptacleStation)
        {
            FactoryReceptacleStation receptacleTarget = (FactoryReceptacleStation)target;

            if (receptacleTarget.HeldItem != null)
                return false;

            receptacleTarget.HeldItem = HeldItem;
            HeldItem = null;
            Releasing = false;
            _justReleased = true;

            if (Model != null)
            {
                GameObject.Destroy(Model.HeldModel.Model);
                Model.HeldModel = null;
            }

            return true;
        }

        return false;
    }
}