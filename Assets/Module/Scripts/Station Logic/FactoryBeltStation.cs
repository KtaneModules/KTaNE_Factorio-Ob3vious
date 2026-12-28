using System;
using System.Collections.Generic;
using System.Linq;

public class FactoryBeltStation : FactoryStation
{
    //URDL
    public int Direction { get; private set; }

    public bool StartTop { get; private set; }
    public bool EndTop { get; private set; }

    public FactoryBeltStation StackedBelt;

    private List<FactoryBeltStation> _feeds = new List<FactoryBeltStation>();
    private bool _hasTransferred = false;

    public AssemblyMaterial HeldItem { get; set; }

    public FactoryBeltModel Model { get; set; }

    public FactoryBeltStation(FactoryField field, int[] coordinate, int direction, bool startTop, bool endTop) : base(field, new List<int[]> { coordinate })
    {
        Direction = direction;
        StartTop = startTop;
        EndTop = endTop;
    }

    public int[] GetFacingCoordinate()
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

    public void ClearBeltSources()
    {
        _feeds.Clear();
        _hasTransferred = false;
    }

    public void AttachBeltSource()
    {
        FactoryStation station = Field.Get(GetFacingCoordinate());

        if (station is FactoryBeltStation)
        {
            FactoryBeltStation beltStation = (FactoryBeltStation)station;
            if (beltStation.StartTop != EndTop)
            {
                beltStation = beltStation.StackedBelt;

                if (beltStation == null)
                    return;
            }

            if ((beltStation.Direction - Direction + 4) % 4 == 2)
                return;

            if (beltStation.Direction != Direction && (beltStation.StartTop ^ beltStation.EndTop))
                return;

            beltStation._feeds.Add(this);
        }

        Model.Update(1);
    }

    public virtual void TryAccept()
    {
        if (HeldItem != null || _hasTransferred)
        {
            Model.Update(0);
            return;
        }
        _feeds = _feeds.OrderBy(x => (Direction - x.Direction + 4) % 4).ToList();
        foreach (FactoryBeltStation feed in _feeds)
        {
            if (feed.HeldItem == null || feed._hasTransferred)
                continue;

            _hasTransferred = true;
            HeldItem = feed.HeldItem;
            feed.HeldItem = null;

            if (Model != null && feed.Model != null)
            {
                Model.HeldModel = feed.Model.HeldModel;
                feed.Model.HeldModel = null;
                Model.Update(0);
            }

            feed.TryAccept();
            return;
        }
    }
}
