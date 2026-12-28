using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class FactoryField
{
    public FactoryStation[,] Field { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }

    public Action<bool, bool> OnCleanup = (_1, _2) => { };

    private List<FactoryInserterStation> _inserters;
    private List<FactoryBeltStation> _belts;
    private List<FactoryAssemblyStation> _assemblers;
    private FactoryReceptacleStation _receptacle;

    private List<FactoryStation> _additions;
    private List<FactoryStation> _removals;

    public FactoryField(int width, int height)
    {
        Width = width; Height = height;
        Field = new FactoryStation[Width, Height];

        _inserters = new List<FactoryInserterStation>();
        _belts = new List<FactoryBeltStation>();
        _assemblers = new List<FactoryAssemblyStation>();

        _additions = new List<FactoryStation>();
        _removals = new List<FactoryStation>();
    }

    public FactoryStation Get(int[] coordinate)
    {
        if (coordinate[0] >= Width || coordinate[1] >= Height || coordinate[0] < 0 || coordinate[1] < 0)
            return null;
        return Field[coordinate[0], coordinate[1]];
    }

    public bool? GetFutureOccupied(int[] coordinate)
    {
        if (_removals.Any(x => x.OccupiedCoordinates.Any(y => y[0] == coordinate[0] && y[1] == coordinate[1])))
            return null;
        int potentialAddition = _additions.IndexOf(x => x.OccupiedCoordinates.Any(y => y[0] == coordinate[0] && y[1] == coordinate[1]));
        if (potentialAddition >= 0)
            return true;
        return Get(coordinate) != null;
    }

    public bool HasReceptacle()
    {
        return _additions.Any(x => x is FactoryReceptacleStation) || (!_removals.Any(x => x is FactoryReceptacleStation) && _receptacle != null);
    }

    public void RemoveReceptacle()
    {
        Remove(_receptacle);
    }

    public IEnumerator RunFactory()
    {
        float t = 0;
        while (true)
        {
            BeginStep();

            while (t < 1)
            {
                foreach (FactoryInserterStation station in _inserters)
                    if (station.Model != null)
                        station.Model.Update(t);
                foreach (FactoryBeltStation station in _belts)
                    if (station.Model != null)
                        station.Model.Update(t);
                foreach (FactoryAssemblyStation station in _assemblers)
                    if (station.Model != null)
                        station.Model.Update(t);

                t += Time.deltaTime;
                yield return null;
            }
            t -= 1;

            EndStep();
        }
    }

    public void BeginStep()
    {
        HandleAssemblerBegin();
        HandleGeneratorBegin();
        HandleInserterBegin();
        HandleBeltBegin();
    }

    public void EndStep()
    {
        HandleInserterEnd();
        HandleReceptacleEnd();

        HandleAdditionsRemovals();
    }

    private void HandleAdditionsRemovals()
    {
        bool added = false, removed = false;
        foreach (FactoryStation station in _additions)
        {
            added = true;

            if (station is FactoryInserterStation)
                _inserters.Add((FactoryInserterStation)station);
            if (station is FactoryBeltStation)
                _belts.Add((FactoryBeltStation)station);
            if (station is FactoryAssemblyStation)
                _assemblers.Add((FactoryAssemblyStation)station);
            if (station is FactoryReceptacleStation)
                _receptacle = (FactoryReceptacleStation)station;

            if (station is FactoryBeltStation && Get(station.OccupiedCoordinates[0]) != null)
                ((FactoryBeltStation)Get(station.OccupiedCoordinates[0])).StackedBelt = (FactoryBeltStation)station;
            else
                foreach (int[] coordinate in station.OccupiedCoordinates)
                    Field[coordinate[0], coordinate[1]] = station;

            station.OnAdd();
        }
        _additions.Clear();

        foreach (FactoryStation station in _removals)
        {
            removed = true;

            if (station is FactoryInserterStation)
                _inserters.Remove((FactoryInserterStation)station);
            if (station is FactoryBeltStation)
                _belts.Remove((FactoryBeltStation)station);
            if (station is FactoryAssemblyStation)
                _assemblers.Remove((FactoryAssemblyStation)station);
            if (station is FactoryReceptacleStation)
                _receptacle = null;

            foreach (int[] coordinate in station.OccupiedCoordinates)
                Field[coordinate[0], coordinate[1]] = null;

            station.OnRemove();
            if (station is FactoryBeltStation && ((FactoryBeltStation)station).StackedBelt != null)
                ((FactoryBeltStation)station).StackedBelt.OnRemove();
        }
        _removals.Clear();

        OnCleanup(added, removed);
    }

    private void HandleInserterBegin()
    {
        List<FactoryInserterStation> usedInserters = new List<FactoryInserterStation>();
        foreach (FactoryInserterStation inserter in _inserters)
            if (inserter.TryPickup())
                usedInserters.Add(inserter);
        _inserters.RemoveAll(x => usedInserters.Contains(x));
        _inserters.AddRange(usedInserters);
    }

    private void HandleInserterEnd()
    {
        List<FactoryInserterStation> usedInserters = new List<FactoryInserterStation>();
        foreach (FactoryInserterStation inserter in _inserters)
            if (inserter.TryDrop())
                usedInserters.Add(inserter);
        _inserters.RemoveAll(x => usedInserters.Contains(x));
        _inserters.AddRange(usedInserters);
    }

    private void HandleGeneratorBegin()
    {
        foreach (FactoryBeltStation belt in _belts)
            if (belt is FactoryGeneratorStation)
            {
                FactoryGeneratorStation generator = (FactoryGeneratorStation)belt;
                if (generator.HeldItem == null)
                    generator.RefillGenerator();
            }
    }

    private void HandleBeltBegin()
    {
        foreach (FactoryBeltStation belt in _belts)
        {
            belt.ClearBeltSources();
        }
        foreach (FactoryBeltStation belt in _belts)
        {
            belt.AttachBeltSource();
        }
        foreach (FactoryBeltStation belt in _belts)
        {
            belt.TryAccept();
        }
    }

    private void HandleAssemblerBegin()
    {
        foreach (FactoryAssemblyStation assembler in _assemblers)
            assembler.TryAssemble();
    }

    private void HandleReceptacleEnd()
    {
        if (_receptacle == null)
            return;
        _receptacle.TrySubmit();
    }

    public void Add(FactoryStation station)
    {
        _additions.Add(station);
    }

    public void Remove(FactoryStation station)
    {
        _removals.Add(station);
    }

    public void ClearNonGenerators()
    {
        for (int i = 0; i < Width; i++)
            for (int j = 0; j < Height; j++)
            {
                FactoryStation station = Get(new int[] { i, j });
                if (station == null || station is FactoryGeneratorStation || _removals.Contains(station))
                    continue;

                Remove(station);
            }
    }
}
